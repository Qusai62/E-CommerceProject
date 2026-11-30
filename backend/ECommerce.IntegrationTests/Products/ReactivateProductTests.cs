using ECommerce.Application.Catalog.Response;
using ECommerce.Domain.Catalog;
using ECommerce.Infrastructure.Persistence;
using ECommerce.IntegrationTests.Builders;
using ECommerce.IntegrationTests.Cleaners;
using ECommerce.IntegrationTests.Fixtures;
using ECommerce.IntegrationTests.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ECommerce.IntegrationTests.Products
{
    [Collection("Integration Tests")]
    public class ReactivateProductTests
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly TestDataSeeder _seeder;
        private readonly TestDataCleaner _cleaner;

        public ReactivateProductTests(
            IntegrationTestFixture fixture)
        {
            _factory = fixture.Factory;
            _seeder = new TestDataSeeder(_factory.Services);
            _cleaner = new TestDataCleaner(_factory.Services);

        }

        [Fact]
        public async Task ReactivateProduct_WithValidInactiveProduct_Returns200AndUpdatesDatabase()
        {
            // Arrange
            using var client = await _factory.CreateCsrfClientAsync();

            var suffix = Guid.NewGuid().ToString("N");

            var originalTimestamp = DateTime.UtcNow.AddDays(-1);

            var brandSlug = $"test-brand-{suffix}";
            var categorySlug = $"test-category-{suffix}";
            var productSlug = $"test-product-{suffix}";
            var productName = $"Test Product {suffix}";

            const string description = "Testing product reactivation";

            long productId = 0;
            long brandId = 0;
            long categoryId = 0;

            DateTime originalCreatedAt;
            DateTime originalUpdatedAt;

            try
            {
                // Arrange: Build the required entities

                var brand = new BrandTestDataBuilder()
                    .WithName($"Test Brand {suffix}")
                    .WithSlug(brandSlug)
                    .WithActiveStatus(true)
                    .WithTimestamp(originalTimestamp)
                    .Build();

                var category = new CategoryTestDataBuilder()
                    .WithName($"Test Category {suffix}")
                    .WithSlug(categorySlug)
                    .WithActiveStatus(true)
                    .WithTimestamp(originalTimestamp)
                    .Build();

                var product = new ProductTestDataBuilder()
                    .WithName(productName)
                    .WithSlug(productSlug)
                    .WithDescription(description)
                    .WithActiveStatus(false)
                    .WithBrand(brand)
                    .WithCategory(category)
                    .WithTimestamp(originalTimestamp)
                    .Build();

                // Arrange: Persist the complete entity graph
                await _seeder.SeedProductAsync(product);

                // Capture the generated database IDs
                productId = product.ProductId;
                brandId = brand.BrandId;
                categoryId = category.CategoryId;

                // Arrange: Capture the original persisted state
                using (var arrangeScope = _factory.Services.CreateScope())
                {
                    var db = arrangeScope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    var originalProduct = await db.Products
                        .AsNoTracking()
                        .SingleAsync(p => p.ProductId == productId);

                    originalCreatedAt = originalProduct.CreatedAtUtc;
                    originalUpdatedAt = originalProduct.UpdatedAtUtc;

                    // Verify the initial state
                    Assert.False(originalProduct.IsActive);

                    Assert.Equal(brandId, originalProduct.BrandId);
                    Assert.Equal(categoryId, originalProduct.CategoryId);
                }

                // Act
                using var response = await client.PatchAsync(
                    $"/api/products/{productId}/reactivate",
                    null);

                // Assert: HTTP response
                Assert.Equal(
                    HttpStatusCode.OK,
                    response.StatusCode);

                var result = await response.Content
                    .ReadFromJsonAsync<ProductActivationResponse>();

                Assert.NotNull(result);

                Assert.Equal(productId, result.ProductId);

                Assert.True(result.IsActive);

                Assert.NotNull(result.UpdatedAtUtc);

                Assert.True(
                    result.UpdatedAtUtc.Value > originalUpdatedAt);

                // Assert: Database persistence
                using var verificationScope =
                    _factory.Services.CreateScope();

                var verificationDb = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var savedProduct = await verificationDb.Products
                    .AsNoTracking()
                    .SingleAsync(p => p.ProductId == productId);

                // Verify the state transition
                Assert.True(savedProduct.IsActive);

                // Verify the update timestamp changed
                Assert.True(
                    savedProduct.UpdatedAtUtc > originalUpdatedAt);

                // Verify the response matches the persisted timestamp
                Assert.True(
                    Math.Abs(
                        (result.UpdatedAtUtc.Value - savedProduct.UpdatedAtUtc)
                            .TotalMilliseconds) < 1,
                    "Response and database timestamps do not match.");

                // Verify unrelated properties remain unchanged
                Assert.Equal(productId, savedProduct.ProductId);

                Assert.Equal(productName, savedProduct.Name);

                Assert.Equal(productSlug, savedProduct.Slug);

                Assert.Equal(description, savedProduct.Description);

                Assert.Equal(brandId, savedProduct.BrandId);

                Assert.Equal(categoryId, savedProduct.CategoryId);

                Assert.Equal(
                    originalCreatedAt,
                    savedProduct.CreatedAtUtc);
            }
            finally
            {
                // Clean up test data
                await _cleaner.CleanProductAsync(
                    productId,
                    brandId,
                    categoryId,
                    productSlug,
                    brandSlug,
                    categorySlug);
            }
        }


        [Fact]
        public async Task ReactivateProduct_WhenProductDoesNotExist_Returns404()
        {
            // Arrange
            using var client =
                await _factory.CreateAuthenticatedStoreOwnerClientAsync();

            const long productId = long.MaxValue;

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var productExists = await db.Products
                    .AnyAsync(p => p.ProductId == productId);

                Assert.False(productExists);
            }

            // Act
            using var response = await client.PatchAsync(
                $"/api/products/{productId}/reactivate",
                null);

            // Assert
            Assert.Equal(
                HttpStatusCode.NotFound,
                response.StatusCode);

            var body = await response.Content
                .ReadAsStringAsync();

            Assert.Contains("ProductNotFound", body);
        }

        [Theory]
        [InlineData(0L)]
        [InlineData(-1L)]
        public async Task ReactivateProduct_WithInvalidProductId_Returns400(
    long productId)
        {
            // Arrange
            using var client =
                await _factory.CreateAuthenticatedStoreOwnerClientAsync();

            // Act
            using var response = await client.PatchAsync(
                $"/api/products/{productId}/reactivate",
                null);

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);

            var body = await response.Content.ReadAsStringAsync();

            Assert.Contains("InvalidProductId", body);
        }

        [Fact]
        public async Task ReactivateProduct_WhenProductAlreadyActive_Returns409()
        {
            // Arrange
            using var client =
                await _factory.CreateAuthenticatedStoreOwnerClientAsync();

            var timestamp = DateTime.UtcNow.AddDays(-1);

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .WithTimestamp(timestamp)
                .Build();

            // Capture original slugs for fallback cleanup
            var productSlug = product.Slug;
            var brandSlug = brand.Slug;
            var categorySlug = category.Slug;

            try
            {
                await _seeder.SeedProductAsync(product);

                DateTime originalUpdatedAt;

                using (var arrangeScope =
                    _factory.Services.CreateScope())
                {
                    var db = arrangeScope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    var original = await db.Products
                        .AsNoTracking()
                        .SingleAsync(p =>
                            p.ProductId == product.ProductId);

                    Assert.True(original.IsActive);

                    originalUpdatedAt = original.UpdatedAtUtc;
                }

                // Act
                using var response = await client.PatchAsync(
                    $"/api/products/{product.ProductId}/reactivate",
                    null);

                // Assert: HTTP response
                Assert.Equal(
                    HttpStatusCode.Conflict,
                    response.StatusCode);

                var body = await response.Content
                    .ReadAsStringAsync();

                Assert.Contains("ProductAlreadyActive", body);

                // Assert: Database state remains unchanged
                using var verificationScope =
                    _factory.Services.CreateScope();

                var dbContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var savedProduct = await dbContext.Products
                    .AsNoTracking()
                    .SingleAsync(p =>
                        p.ProductId == product.ProductId);

                Assert.True(savedProduct.IsActive);

                Assert.Equal(
                    originalUpdatedAt,
                    savedProduct.UpdatedAtUtc);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: product.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productSlug,
                    brandSlug: brandSlug,
                    categorySlug: categorySlug);
            }
        }

        [Fact]
        public async Task ReactivateProduct_WhenBrandIsMissing_Returns409()
        {
            // Arrange
            using var client =
                await _factory.CreateAuthenticatedStoreOwnerClientAsync();

            var timestamp = DateTime.UtcNow.AddDays(-1);

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithActiveStatus(false)
                .WithBrand(null)
                .WithCategory(category)
                .WithTimestamp(timestamp)
                .Build();

            var productSlug = product.Slug;
            var categorySlug = category.Slug;

            try
            {
                await _seeder.SeedProductAsync(product);

                DateTime originalUpdatedAt;

                using (var arrangeScope =
                    _factory.Services.CreateScope())
                {
                    var db = arrangeScope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    var original = await db.Products
                        .AsNoTracking()
                        .SingleAsync(p =>
                            p.ProductId == product.ProductId);

                    Assert.False(original.IsActive);

                    Assert.Null(original.BrandId);

                    Assert.Equal(
                        category.CategoryId,
                        original.CategoryId);

                    originalUpdatedAt = original.UpdatedAtUtc;
                }

                // Act
                using var response = await client.PatchAsync(
                    $"/api/products/{product.ProductId}/reactivate",
                    null);

                // Assert: HTTP response
                Assert.Equal(
     HttpStatusCode.Conflict,
     response.StatusCode);

                var body = await response.Content
                    .ReadAsStringAsync();

                Assert.Contains("InvalidCatalogReferences", body);

                // Assert: Database state
                using var verificationScope =
                    _factory.Services.CreateScope();

                var dbContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var savedProduct = await dbContext.Products
                    .AsNoTracking()
                    .SingleAsync(p =>
                        p.ProductId == product.ProductId);

                Assert.False(savedProduct.IsActive);

                Assert.Null(savedProduct.BrandId);

                Assert.Equal(
                    category.CategoryId,
                    savedProduct.CategoryId);

                Assert.Equal(
                    originalUpdatedAt,
                    savedProduct.UpdatedAtUtc);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: product.ProductId,
                    brandId: 0,
                    categoryId: category.CategoryId,
                    productSlug: productSlug,
                    brandSlug: null,
                    categorySlug: categorySlug);
            }
        }

        [Fact]
        public async Task ReactivateProduct_WhenCategoryIsMissing_Returns409()
        {
            // Arrange
            using var client =
                await _factory.CreateAuthenticatedStoreOwnerClientAsync();

            var timestamp = DateTime.UtcNow.AddDays(-1);

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithActiveStatus(false)
                .WithBrand(brand)
                .WithCategory(null)
                .WithTimestamp(timestamp)
                .Build();

            var productSlug = product.Slug;
            var brandSlug = brand.Slug;

            try
            {
                await _seeder.SeedProductAsync(product);

                DateTime originalUpdatedAt;

                using (var arrangeScope =
                    _factory.Services.CreateScope())
                {
                    var db = arrangeScope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    var original = await db.Products
                        .AsNoTracking()
                        .SingleAsync(p =>
                            p.ProductId == product.ProductId);

                    Assert.False(original.IsActive);

                    Assert.Null(original.CategoryId);

                    Assert.Equal(
                        brand.BrandId,
                        original.BrandId);

                    originalUpdatedAt = original.UpdatedAtUtc;
                }

                // Act
                using var response = await client.PatchAsync(
                    $"/api/products/{product.ProductId}/reactivate",
                    null);

                // Assert: HTTP response
                Assert.Equal(
                    HttpStatusCode.Conflict,
                    response.StatusCode);

                var body = await response.Content
                    .ReadAsStringAsync();

                Assert.Contains("InvalidCatalogReferences", body);

                // Assert: Database state
                using var verificationScope =
                    _factory.Services.CreateScope();

                var dbContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var savedProduct = await dbContext.Products
                    .AsNoTracking()
                    .SingleAsync(p =>
                        p.ProductId == product.ProductId);

                Assert.False(savedProduct.IsActive);

                Assert.Null(savedProduct.CategoryId);

                Assert.Equal(
                    brand.BrandId,
                    savedProduct.BrandId);

                Assert.Equal(
                    originalUpdatedAt,
                    savedProduct.UpdatedAtUtc);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: product.ProductId,
                    brandId: brand.BrandId,
                    categoryId: 0,
                    productSlug: productSlug,
                    brandSlug: brandSlug,
                    categorySlug: null);
            }
        }


        [Fact]
        public async Task ReactivateProduct_WhenBrandIsInactive_Returns409()
        {
            // Arrange
            using var client =
                await _factory.CreateAuthenticatedStoreOwnerClientAsync();

            var timestamp = DateTime.UtcNow.AddDays(-1);

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(false)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithActiveStatus(false)
                .WithBrand(brand)
                .WithCategory(category)
                .WithTimestamp(timestamp)
                .Build();

            var productSlug = product.Slug;
            var brandSlug = brand.Slug;
            var categorySlug = category.Slug;

            try
            {
                await _seeder.SeedProductAsync(product);

                DateTime originalUpdatedAt;

                using (var arrangeScope =
                    _factory.Services.CreateScope())
                {
                    var db = arrangeScope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    var original = await db.Products
                        .AsNoTracking()
                        .Include(p => p.Brand)
                        .Include(p => p.Category)
                        .SingleAsync(p =>
                            p.ProductId == product.ProductId);

                    Assert.False(original.IsActive);

                    Assert.NotNull(original.Brand);
                    Assert.False(original.Brand.IsActive);

                    Assert.NotNull(original.Category);
                    Assert.True(original.Category.IsActive);

                    originalUpdatedAt = original.UpdatedAtUtc;
                }

                // Act
                using var response = await client.PatchAsync(
                    $"/api/products/{product.ProductId}/reactivate",
                    null);

                // Assert: HTTP response
                Assert.Equal(
                    HttpStatusCode.Conflict,
                    response.StatusCode);

                var body = await response.Content
                    .ReadAsStringAsync();

                Assert.Contains("InvalidCatalogReferences", body);

                // Assert: Database state
                using var verificationScope =
                    _factory.Services.CreateScope();

                var dbContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var savedProduct = await dbContext.Products
                    .AsNoTracking()
                    .Include(p => p.Brand)
                    .Include(p => p.Category)
                    .SingleAsync(p =>
                        p.ProductId == product.ProductId);

                Assert.False(savedProduct.IsActive);

                Assert.Equal(brand.BrandId, savedProduct.BrandId);

                Assert.Equal(
                    category.CategoryId,
                    savedProduct.CategoryId);

                Assert.NotNull(savedProduct.Brand);
                Assert.False(savedProduct.Brand.IsActive);

                Assert.NotNull(savedProduct.Category);
                Assert.True(savedProduct.Category.IsActive);

                Assert.Equal(
                    originalUpdatedAt,
                    savedProduct.UpdatedAtUtc);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: product.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productSlug,
                    brandSlug: brandSlug,
                    categorySlug: categorySlug);
            }
        }
        [Fact]
        public async Task ReactivateProduct_WhenCategoryIsInactive_Returns409()
        {
            // Arrange
            using var client =
                await _factory.CreateAuthenticatedStoreOwnerClientAsync();

            var timestamp = DateTime.UtcNow.AddDays(-1);

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(false)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithActiveStatus(false)
                .WithBrand(brand)
                .WithCategory(category)
                .WithTimestamp(timestamp)
                .Build();

            var productSlug = product.Slug;
            var brandSlug = brand.Slug;
            var categorySlug = category.Slug;

            try
            {
                await _seeder.SeedProductAsync(product);

                DateTime originalUpdatedAt;

                using (var arrangeScope =
                    _factory.Services.CreateScope())
                {
                    var db = arrangeScope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    var original = await db.Products
                        .AsNoTracking()
                        .Include(p => p.Brand)
                        .Include(p => p.Category)
                        .SingleAsync(p =>
                            p.ProductId == product.ProductId);

                    Assert.False(original.IsActive);

                    Assert.NotNull(original.Brand);
                    Assert.True(original.Brand.IsActive);

                    Assert.NotNull(original.Category);
                    Assert.False(original.Category.IsActive);

                    originalUpdatedAt = original.UpdatedAtUtc;
                }

                // Act
                using var response = await client.PatchAsync(
                    $"/api/products/{product.ProductId}/reactivate",
                    null);

                // Assert: HTTP response
                Assert.Equal(
                    HttpStatusCode.Conflict,
                    response.StatusCode);

                var body = await response.Content
                    .ReadAsStringAsync();

                Assert.Contains("InvalidCatalogReferences", body);

                // Assert: Database state
                using var verificationScope =
                    _factory.Services.CreateScope();

                var dbContext = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var savedProduct = await dbContext.Products
                    .AsNoTracking()
                    .Include(p => p.Brand)
                    .Include(p => p.Category)
                    .SingleAsync(p =>
                        p.ProductId == product.ProductId);

                Assert.False(savedProduct.IsActive);

                Assert.Equal(brand.BrandId, savedProduct.BrandId);

                Assert.Equal(
                    category.CategoryId,
                    savedProduct.CategoryId);

                Assert.NotNull(savedProduct.Brand);
                Assert.True(savedProduct.Brand.IsActive);

                Assert.NotNull(savedProduct.Category);
                Assert.False(savedProduct.Category.IsActive);

                Assert.Equal(
                    originalUpdatedAt,
                    savedProduct.UpdatedAtUtc);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: product.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productSlug,
                    brandSlug: brandSlug,
                    categorySlug: categorySlug);
            }
        }
    }
}

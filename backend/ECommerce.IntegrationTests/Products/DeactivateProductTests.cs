using ECommerce.Application.Catalog.Response;
using ECommerce.Infrastructure.Persistence;
using ECommerce.IntegrationTests.Builders;
using ECommerce.IntegrationTests.Cleaners;
using ECommerce.IntegrationTests.Fixtures;
using ECommerce.IntegrationTests.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;



namespace ECommerce.IntegrationTests.Products
{
    [Collection("Integration Tests")]
    public class DeactivateProductTests
    {
        private readonly CustomWebApplicationFactory _factory;

        private readonly TestDataSeeder _seeder;

        private readonly TestDataCleaner _cleaner;

        public DeactivateProductTests(
            IntegrationTestFixture fixture)
        {
            _factory = fixture.Factory;

            _seeder = new TestDataSeeder(_factory.Services);

            _cleaner = new TestDataCleaner(_factory.Services);
        }


        [Fact]
        public async Task DeactivateProduct_WithValidActiveProduct_Returns200AndUpdatesDatabase()
        {
            // Arrange
            using var client =
                await _factory.CreateAuthenticatedStoreOwnerClientAsync();

            var originalTimestamp = DateTime.UtcNow.AddDays(-1);

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .WithTimestamp(originalTimestamp)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .WithTimestamp(originalTimestamp)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithDescription("Testing product deactivation")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .WithTimestamp(originalTimestamp)
                .Build();

            // Capture original slugs for fallback cleanup
            var productSlug = product.Slug;
            var brandSlug = brand.Slug;
            var categorySlug = category.Slug;

            try
            {
                // Arrange: Persist the entity graph
                await _seeder.SeedProductAsync(product);

                DateTime originalCreatedAt;
                DateTime originalUpdatedAt;

                // Arrange: Verify original database state
                using (var arrangeScope =
                    _factory.Services.CreateScope())
                {
                    var db = arrangeScope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    var originalProduct = await db.Products
                        .AsNoTracking()
                        .SingleAsync(p =>
                            p.ProductId == product.ProductId);

                    Assert.True(originalProduct.IsActive);

                    Assert.Equal(
                        brand.BrandId,
                        originalProduct.BrandId);

                    Assert.Equal(
                        category.CategoryId,
                        originalProduct.CategoryId);

                    originalCreatedAt = originalProduct.CreatedAtUtc;

                    originalUpdatedAt = originalProduct.UpdatedAtUtc;
                }

                // Act
                using var response = await client.PatchAsync(
                    $"/api/products/{product.ProductId}/deactivate",
                    null);

                // Assert: HTTP response
                Assert.Equal(
                    HttpStatusCode.OK,
                    response.StatusCode);

                var result = await response.Content
                    .ReadFromJsonAsync<ProductActivationResponse>();

                Assert.NotNull(result);

                Assert.Equal(
                    product.ProductId,
                    result.ProductId);

                Assert.False(result.IsActive);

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
                    .SingleAsync(p =>
                        p.ProductId == product.ProductId);

                // Verify state transition
                Assert.False(savedProduct.IsActive);

                // Verify update timestamp
                Assert.True(
                    savedProduct.UpdatedAtUtc > originalUpdatedAt);

                // Verify response matches database timestamp
                Assert.True(
                    Math.Abs(
                        (result.UpdatedAtUtc.Value -
                         savedProduct.UpdatedAtUtc)
                        .TotalMilliseconds) < 1,
                    "Response and database timestamps do not match.");

                // Verify unrelated properties remain unchanged
                Assert.Equal(
                    product.ProductId,
                    savedProduct.ProductId);

                Assert.Equal(
                    product.Name,
                    savedProduct.Name);

                Assert.Equal(
                    productSlug,
                    savedProduct.Slug);

                Assert.Equal(
                    product.Description,
                    savedProduct.Description);

                Assert.Equal(
                    brand.BrandId,
                    savedProduct.BrandId);

                Assert.Equal(
                    category.CategoryId,
                    savedProduct.CategoryId);

                Assert.Equal(
                    originalCreatedAt,
                    savedProduct.CreatedAtUtc);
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
        public async Task DeactivateProduct_WhenProductDoesNotExist_Returns404()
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
                $"/api/products/{productId}/deactivate",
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
        public async Task DeactivateProduct_WithInvalidProductId_Returns400(
    long productId)
        {
            // Arrange
            using var client =
                await _factory.CreateAuthenticatedStoreOwnerClientAsync();

            // Act
            using var response = await client.PatchAsync(
                $"/api/products/{productId}/deactivate",
                null);

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);

            var body = await response.Content
                .ReadAsStringAsync();

            Assert.Contains("InvalidProductId", body);
        }


        [Fact]
        public async Task DeactivateProduct_WhenProductAlreadyInactive_Returns409()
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
                .WithActiveStatus(false)
                .WithBrand(brand)
                .WithCategory(category)
                .WithTimestamp(timestamp)
                .Build();

            // Capture slugs for fallback cleanup
            var productSlug = product.Slug;
            var brandSlug = brand.Slug;
            var categorySlug = category.Slug;

            try
            {
                // Arrange: Persist the entity graph
                await _seeder.SeedProductAsync(product);

                DateTime originalCreatedAt;
                DateTime originalUpdatedAt;

                // Arrange: Verify the original database state
                using (var arrangeScope =
                    _factory.Services.CreateScope())
                {
                    var db = arrangeScope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    var originalProduct = await db.Products
                        .AsNoTracking()
                        .SingleAsync(p =>
                            p.ProductId == product.ProductId);

                    Assert.False(originalProduct.IsActive);

                    Assert.Equal(
                        brand.BrandId,
                        originalProduct.BrandId);

                    Assert.Equal(
                        category.CategoryId,
                        originalProduct.CategoryId);

                    originalCreatedAt = originalProduct.CreatedAtUtc;
                    originalUpdatedAt = originalProduct.UpdatedAtUtc;
                }

                // Act
                using var response = await client.PatchAsync(
                    $"/api/products/{product.ProductId}/deactivate",
                    null);

                // Assert: HTTP response
                Assert.Equal(
                    HttpStatusCode.Conflict,
                    response.StatusCode);

                var body = await response.Content
                    .ReadAsStringAsync();

                Assert.Contains("ProductAlreadyInactive", body);

                // Assert: Database state
                using var verificationScope =
                    _factory.Services.CreateScope();

                var verificationDb = verificationScope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var savedProduct = await verificationDb.Products
                    .AsNoTracking()
                    .SingleAsync(p =>
                        p.ProductId == product.ProductId);

                // Verify that the product remains inactive
                Assert.False(savedProduct.IsActive);

                // Verify that timestamps remain unchanged
                Assert.Equal(
                    originalUpdatedAt,
                    savedProduct.UpdatedAtUtc);

                Assert.Equal(
                    originalCreatedAt,
                    savedProduct.CreatedAtUtc);

                // Verify that unrelated properties remain unchanged
                Assert.Equal(
                    product.ProductId,
                    savedProduct.ProductId);

                Assert.Equal(
                    product.Name,
                    savedProduct.Name);

                Assert.Equal(
                    productSlug,
                    savedProduct.Slug);

                Assert.Equal(
                    product.Description,
                    savedProduct.Description);

                Assert.Equal(
                    brand.BrandId,
                    savedProduct.BrandId);

                Assert.Equal(
                    category.CategoryId,
                    savedProduct.CategoryId);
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

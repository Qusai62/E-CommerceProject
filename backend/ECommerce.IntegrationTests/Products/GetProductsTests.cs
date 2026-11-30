using ECommerce.Application.Catalog.GetProducts;
using ECommerce.Application.Common.Pagination;
using ECommerce.Domain.Catalog;
using ECommerce.Infrastructure.Persistence;
using ECommerce.IntegrationTests.Builders;
using ECommerce.IntegrationTests.Cleaners;
using ECommerce.IntegrationTests.Fixtures;
using ECommerce.IntegrationTests.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce.IntegrationTests.Products
{
    [Collection("Integration Tests")]
    public class GetProductsTests
    {
        private readonly CustomWebApplicationFactory _factory;

        private readonly TestDataSeeder _seeder;

        private readonly TestDataCleaner _cleaner;

        public GetProductsTests(
            IntegrationTestFixture fixture)
        {
            _factory = fixture.Factory;

            _seeder = new TestDataSeeder(_factory.Services);

            _cleaner = new TestDataCleaner(_factory.Services);
        }

        [Fact]
        public async Task GetProducts_WithActiveProduct_Returns200AndProduct()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var suffix = Guid.NewGuid().ToString("N");

            var productName = $"TestProduct-{suffix}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithName(productName)
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            // Capture slugs for fallback cleanup
            var productSlug = product.Slug;
            var brandSlug = brand.Slug;
            var categorySlug = category.Slug;

            try
            {
                // Arrange: Persist the entity graph
                await _seeder.SeedProductAsync(product);

                // Act
                // Act
                using var response = await client.GetAsync(
                    $"/api/products" +
                    $"?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(productName)}" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
     .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination metadata
                Assert.Equal(1, result.PageNumber);

                Assert.Equal(10, result.PageSize);

                Assert.Equal(1, result.TotalCount);

                // Assert: Returned product
                var returnedProduct = Assert.Single(result.Items);

                Assert.Equal(
                    product.ProductId,
                    returnedProduct.ProductId);

                Assert.Equal(
                    product.Name,
                    returnedProduct.Name);

                Assert.Equal(
                    product.Slug,
                    returnedProduct.Slug);

                Assert.Equal(
                    brand.BrandId,
                    returnedProduct.BrandId);

                Assert.Equal(
                    category.CategoryId,
                    returnedProduct.CategoryId);

                // No active variants exist
                Assert.Null(returnedProduct.PriceFrom);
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
        public async Task GetProducts_WhenProductIsInactive_ExcludesProduct()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var productName = $"TestProduct-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithName(productName)
                .WithActiveStatus(false)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productSlug = product.Slug;
            var brandSlug = brand.Slug;
            var categorySlug = category.Slug;

            try
            {
                await _seeder.SeedProductAsync(product);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products" +
                    $"?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(productName)}" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination metadata
                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(0, result.TotalCount);

                // Assert: Inactive product is excluded
                Assert.Empty(result.Items);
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
        public async Task GetProducts_WhenBrandIsInactive_ExcludesProduct()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var productName = $"TestProduct-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(false)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithName(productName)
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productSlug = product.Slug;
            var brandSlug = brand.Slug;
            var categorySlug = category.Slug;

            try
            {
                await _seeder.SeedProductAsync(product);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products" +
                    $"?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(productName)}" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(0, result.TotalCount);

                // Assert: Product with inactive Brand is excluded
                Assert.Empty(result.Items);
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
        public async Task GetProducts_WhenActiveProductHasNoBrand_IncludesProduct()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var productName = $"TestProduct-{Guid.NewGuid():N}";

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithName(productName)
                .WithActiveStatus(true)
                .WithBrand(null)
                .WithCategory(category)
                .Build();

            var productSlug = product.Slug;
            var categorySlug = category.Slug;

            try
            {
                await _seeder.SeedProductAsync(product);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products" +
                    $"?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(productName)}" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(1, result.TotalCount);

                // Assert: Active product is included
                var returnedProduct = Assert.Single(result.Items);

                Assert.Equal(
                    product.ProductId,
                    returnedProduct.ProductId);

                Assert.Equal(
                    product.Name,
                    returnedProduct.Name);

                Assert.Equal(
                    productSlug,
                    returnedProduct.Slug);

                Assert.Null(returnedProduct.BrandId);

                Assert.Equal(
                    category.CategoryId,
                    returnedProduct.CategoryId);

                Assert.Null(returnedProduct.PriceFrom);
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
        public async Task GetProducts_WithPartialNameSearch_ReturnsMatchingProducts()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var suffix = Guid.NewGuid().ToString("N");

            var search = $"Phone-{suffix}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var matchingProduct = new ProductTestDataBuilder()
                .WithName($"Samsung {search} 128GB")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var nonMatchingProduct = new ProductTestDataBuilder()
                .WithName($"Samsung Laptop-{suffix}")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            try
            {
                await _seeder.SeedProductsAsync(
                    matchingProduct,
                    nonMatchingProduct);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&brandId={brand.BrandId}" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination
                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(1, result.TotalCount);

                // Assert: Matching product is included
                var returnedProduct = Assert.Single(result.Items);

                Assert.Equal(
                    matchingProduct.ProductId,
                    returnedProduct.ProductId);

                Assert.Equal(
                    matchingProduct.Name,
                    returnedProduct.Name);

                // Assert: Nonmatching product is excluded
                Assert.DoesNotContain(
                    result.Items,
                    p => p.ProductId == nonMatchingProduct.ProductId);
            }
            finally
            {
                // Delete the first product only
                await _cleaner.CleanProductAsync(
                    productId: matchingProduct.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: matchingProduct.Slug,
                    brandSlug: null,
                    categorySlug: null);

                // Delete the second product and shared references
                await _cleaner.CleanProductAsync(
                    productId: nonMatchingProduct.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: nonMatchingProduct.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithBrandFilter_ReturnsOnlyMatchingProducts()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var suffix = Guid.NewGuid().ToString("N");

            var search = $"TestBrandFilter-{suffix}";

            var samsungBrand = new BrandTestDataBuilder()
                .WithName($"Samsung-{suffix}")
                .WithActiveStatus(true)
                .Build();

            var appleBrand = new BrandTestDataBuilder()
                .WithName($"Apple-{suffix}")
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var samsungProduct = new ProductTestDataBuilder()
                .WithName($"{search} Samsung Phone")
                .WithActiveStatus(true)
                .WithBrand(samsungBrand)
                .WithCategory(category)
                .Build();

            var appleProduct = new ProductTestDataBuilder()
                .WithName($"{search} Apple Phone")
                .WithActiveStatus(true)
                .WithBrand(appleBrand)
                .WithCategory(category)
                .Build();

            try
            {
                await _seeder.SeedProductsAsync(
                    samsungProduct,
                    appleProduct);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&brandId={samsungBrand.BrandId}" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(1, result.TotalCount);

                var returnedProduct = Assert.Single(result.Items);

                Assert.Equal(
                    samsungProduct.ProductId,
                    returnedProduct.ProductId);

                Assert.Equal(
                    samsungBrand.BrandId,
                    returnedProduct.BrandId);

                Assert.DoesNotContain(
                    result.Items,
                    p => p.ProductId == appleProduct.ProductId);
            }
            finally
            {
                // Delete Samsung product and its Brand
                // Keep the shared Category
                await _cleaner.CleanProductAsync(
                    productId: samsungProduct.ProductId,
                    brandId: samsungBrand.BrandId,
                    categoryId: 0,
                    productSlug: samsungProduct.Slug,
                    brandSlug: samsungBrand.Slug,
                    categorySlug: null);

                // Delete Apple product, its Brand
                // and the shared Category
                await _cleaner.CleanProductAsync(
                    productId: appleProduct.ProductId,
                    brandId: appleBrand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: appleProduct.Slug,
                    brandSlug: appleBrand.Slug,
                    categorySlug: category.Slug);
            }
        }
        [Fact]
        public async Task GetProducts_WithCategoryFilter_ReturnsOnlyMatchingProducts()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var suffix = Guid.NewGuid().ToString("N");

            var search = $"TestCategoryFilter-{suffix}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var mobileCategory = new CategoryTestDataBuilder()
                .WithName($"Mobile Phones-{suffix}")
                .WithActiveStatus(true)
                .Build();

            var laptopCategory = new CategoryTestDataBuilder()
                .WithName($"Laptops-{suffix}")
                .WithActiveStatus(true)
                .Build();

            var mobileProduct = new ProductTestDataBuilder()
                .WithName($"{search} Samsung Phone")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(mobileCategory)
                .Build();

            var laptopProduct = new ProductTestDataBuilder()
                .WithName($"{search} Samsung Laptop")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(laptopCategory)
                .Build();

            try
            {
                await _seeder.SeedProductsAsync(
                    mobileProduct,
                    laptopProduct);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&categoryId={mobileCategory.CategoryId}" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(1, result.TotalCount);

                var returnedProduct = Assert.Single(result.Items);

                Assert.Equal(
                    mobileProduct.ProductId,
                    returnedProduct.ProductId);

                Assert.Equal(
                    mobileCategory.CategoryId,
                    returnedProduct.CategoryId);

                Assert.DoesNotContain(
                    result.Items,
                    p => p.ProductId == laptopProduct.ProductId);
            }
            finally
            {
                // Delete Mobile Product and its Category
                // Keep the shared Brand
                await _cleaner.CleanProductAsync(
                    productId: mobileProduct.ProductId,
                    brandId: 0,
                    categoryId: mobileCategory.CategoryId,
                    productSlug: mobileProduct.Slug,
                    brandSlug: null,
                    categorySlug: mobileCategory.Slug);

                // Delete Laptop Product, its Category
                // and the shared Brand
                await _cleaner.CleanProductAsync(
                    productId: laptopProduct.ProductId,
                    brandId: brand.BrandId,
                    categoryId: laptopCategory.CategoryId,
                    productSlug: laptopProduct.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: laptopCategory.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithPriceFilterAndNoVariants_ExcludesProduct()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var productName = $"TestPriceFilter-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithName(productName)
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productSlug = product.Slug;
            var brandSlug = brand.Slug;
            var categorySlug = category.Slug;

            try
            {
                await _seeder.SeedProductAsync(product);

                var url = $"/api/products?pageNumber=1" +
                          $"&pageSize=10" +
                          $"&search={Uri.EscapeDataString(productName)}" +
                          $"&sortBy=createdAt" +
                          $"&sortDirection=desc";

                // Arrange: Verify product is visible without price filter
                using (var baselineResponse = await client.GetAsync(url))
                {
                    Assert.Equal(
                        HttpStatusCode.OK,
                        baselineResponse.StatusCode);

                    var baselineResult = await baselineResponse.Content
                        .ReadFromJsonAsync<
                            PagedResult<ProductListItemResponse>>();

                    Assert.NotNull(baselineResult);

                    Assert.Equal(1, baselineResult.TotalCount);

                    var returnedProduct =
                        Assert.Single(baselineResult.Items);

                    Assert.Equal(
                        product.ProductId,
                        returnedProduct.ProductId);

                    Assert.Null(returnedProduct.PriceFrom);
                }

                // Act: Apply minimum price filter
                using var response = await client.GetAsync(
                    $"{url}&minPrice=100");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);

                // Assert: Product without variants is excluded
                Assert.Equal(0, result.TotalCount);

                Assert.Empty(result.Items);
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
        public async Task GetProducts_WithMultipleVariants_ReturnsLowestActiveVariantPrice()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var productName =
                $"TestPriceFrom-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithName(productName)
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            // First active variant
            var variant1 = new ProductVariantTestDataBuilder()
                .WithPrice(200m)
                .WithActiveStatus(true)
                .Build();

            // Lowest active variant
            var variant2 = new ProductVariantTestDataBuilder()
                .WithPrice(100m)
                .WithActiveStatus(true)
                .Build();

            // Inactive variant with a lower price
            var variant3 = new ProductVariantTestDataBuilder()
                .WithPrice(50m)
                .WithActiveStatus(false)
                .Build();

            // Establish the relationships
            product.Variants.Add(variant1);
            product.Variants.Add(variant2);
            product.Variants.Add(variant3);

            var productSlug = product.Slug;
            var brandSlug = brand.Slug;
            var categorySlug = category.Slug;

            try
            {
                // Arrange: Persist the complete graph
                await _seeder.SeedProductAsync(product);

                // Verify the variants were persisted
                using (var arrangeScope =
                    _factory.Services.CreateScope())
                {
                    var db = arrangeScope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    var savedVariants = await db.ProductVariants
                        .AsNoTracking()
                        .Where(v => v.ProductId == product.ProductId)
                        .ToListAsync();

                    Assert.Equal(3, savedVariants.Count);

                    Assert.Contains(savedVariants, v =>
                        v.Price == 200m && v.IsActive);

                    Assert.Contains(savedVariants, v =>
                        v.Price == 100m && v.IsActive);

                    Assert.Contains(savedVariants, v =>
                        v.Price == 50m && !v.IsActive);
                }

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(productName)}" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination metadata
                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(1, result.TotalCount);

                // Assert: Returned Product
                var returnedProduct = Assert.Single(result.Items);

                Assert.Equal(
                    product.ProductId,
                    returnedProduct.ProductId);

                // Assert: Minimum active variant price
                Assert.NotNull(returnedProduct.PriceFrom);

                Assert.Equal(
                    100m,
                    returnedProduct.PriceFrom.Value);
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
        public async Task GetProducts_WithMinPrice_ReturnsMatchingProducts()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestMinPrice-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var productA = new ProductTestDataBuilder()
                .WithName($"{search} Product A")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productB = new ProductTestDataBuilder()
                .WithName($"{search} Product B")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productC = new ProductTestDataBuilder()
                .WithName($"{search} Product C")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            productA.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(100m)
                    .WithActiveStatus(true)
                    .Build());

            productB.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .WithActiveStatus(true)
                    .Build());

            productC.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(300m)
                    .WithActiveStatus(true)
                    .Build());

            try
            {
                await _seeder.SeedProductsAsync(
                    productA,
                    productB,
                    productC);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&minPrice=200" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination metadata
                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(2, result.TotalCount);

                Assert.Equal(2, result.Items.Count());

                // Assert: Matching products are included
                Assert.Contains(result.Items, p =>
                    p.ProductId == productB.ProductId &&
                    p.PriceFrom == 200m);

                Assert.Contains(result.Items, p =>
                    p.ProductId == productC.ProductId &&
                    p.PriceFrom == 300m);

                // Assert: Nonmatching product is excluded
                Assert.DoesNotContain(result.Items, p =>
                    p.ProductId == productA.ProductId);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: productA.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productA.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productB.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productB.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productC.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productC.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithMaxPrice_ReturnsMatchingProducts()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestMaxPrice-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var productA = new ProductTestDataBuilder()
                .WithName($"{search} Product A")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productB = new ProductTestDataBuilder()
                .WithName($"{search} Product B")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productC = new ProductTestDataBuilder()
                .WithName($"{search} Product C")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            productA.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(100m)
                    .WithActiveStatus(true)
                    .Build());

            productB.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .WithActiveStatus(true)
                    .Build());

            productC.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(300m)
                    .WithActiveStatus(true)
                    .Build());

            try
            {
                await _seeder.SeedProductsAsync(
                    productA,
                    productB,
                    productC);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&maxPrice=200" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination metadata
                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(2, result.TotalCount);

                Assert.Equal(2, result.Items.Count());

                // Assert: Matching products
                Assert.Contains(result.Items, p =>
                    p.ProductId == productA.ProductId &&
                    p.PriceFrom == 100m);

                Assert.Contains(result.Items, p =>
                    p.ProductId == productB.ProductId &&
                    p.PriceFrom == 200m);

                // Assert: Nonmatching product
                Assert.DoesNotContain(result.Items, p =>
                    p.ProductId == productC.ProductId);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: productA.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productA.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productB.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productB.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productC.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productC.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithPriceRange_ReturnsProductsWithMatchingVariant()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestPriceRange-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var productA = new ProductTestDataBuilder()
                .WithName($"{search} Product A")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productB = new ProductTestDataBuilder()
                .WithName($"{search} Product B")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productC = new ProductTestDataBuilder()
                .WithName($"{search} Product C")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productD = new ProductTestDataBuilder()
                .WithName($"{search} Product D")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            // Product A: Below the range
            productA.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(100m)
                    .WithActiveStatus(true)
                    .Build());

            // Product B: Inside the range
            productB.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .WithActiveStatus(true)
                    .Build());

            // Product C: Above the range
            productC.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(300m)
                    .WithActiveStatus(true)
                    .Build());

            // Product D: No individual variant matches
            productD.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(100m)
                    .WithActiveStatus(true)
                    .Build());

            productD.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(300m)
                    .WithActiveStatus(true)
                    .Build());

            try
            {
                await _seeder.SeedProductsAsync(
                    productA,
                    productB,
                    productC,
                    productD);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&minPrice=150" +
                    $"&maxPrice=250" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination metadata
                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(1, result.TotalCount);

                // Assert: Matching product
                var returnedProduct = Assert.Single(result.Items);

                Assert.Equal(
                    productB.ProductId,
                    returnedProduct.ProductId);

                Assert.Equal(
                    200m,
                    returnedProduct.PriceFrom);

                // Assert: Excluded products
                Assert.DoesNotContain(result.Items, p =>
                    p.ProductId == productA.ProductId);

                Assert.DoesNotContain(result.Items, p =>
                    p.ProductId == productC.ProductId);

                Assert.DoesNotContain(result.Items, p =>
                    p.ProductId == productD.ProductId);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: productA.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productA.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productB.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productB.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productC.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productC.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productD.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productD.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WhenOnlyInactiveVariantMatchesPriceRange_ExcludesProduct()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestInactiveVariant-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithName(search)
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            // Active variant outside the requested range
            product.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(100m)
                    .WithActiveStatus(true)
                    .Build());

            // Inactive variant inside the requested range
            product.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .WithActiveStatus(false)
                    .Build());

            try
            {
                await _seeder.SeedProductAsync(product);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&minPrice=150" +
                    $"&maxPrice=250" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination metadata
                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(0, result.TotalCount);

                // Assert: Product is excluded
                Assert.Empty(result.Items);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: product.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: product.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WhenAllVariantsAreInactive_ReturnsNullPriceFrom()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestInactivePrices-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithName(search)
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            product.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(100m)
                    .WithActiveStatus(false)
                    .Build());

            product.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .WithActiveStatus(false)
                    .Build());

            try
            {
                await _seeder.SeedProductAsync(product);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination metadata
                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(1, result.TotalCount);

                // Assert: Product is included
                var returnedProduct = Assert.Single(result.Items);

                Assert.Equal(
                    product.ProductId,
                    returnedProduct.ProductId);

                // Assert: No active variant price exists
                Assert.Null(returnedProduct.PriceFrom);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: product.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: product.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithPriceRange_ReturnsOverallMinimumActivePrice()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestOverallMinPrice-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithName(search)
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            // Lowest active price, outside the range
            product.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(100m)
                    .WithActiveStatus(true)
                    .Build());

            // Matching active variant
            product.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .WithActiveStatus(true)
                    .Build());

            // Active variant above the range
            product.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(300m)
                    .WithActiveStatus(true)
                    .Build());

            try
            {
                await _seeder.SeedProductAsync(product);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&minPrice=150" +
                    $"&maxPrice=250" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination metadata
                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(1, result.TotalCount);

                // Assert: Product qualifies through its 200 variant
                var returnedProduct = Assert.Single(result.Items);

                Assert.Equal(
                    product.ProductId,
                    returnedProduct.ProductId);

                // Assert: Overall minimum active variant price
                Assert.Equal(
                    100m,
                    returnedProduct.PriceFrom);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: product.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: product.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithNameAscending_ReturnsProductsInAscendingOrder()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestNameAsc-{Guid.NewGuid():N}";

            var timestamp = DateTime.UtcNow;

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var laptop = new ProductTestDataBuilder()
                .WithName($"{search} Laptop")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-3))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var camera = new ProductTestDataBuilder()
                .WithName($"{search} Camera")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-2))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var monitor = new ProductTestDataBuilder()
                .WithName($"{search} Monitor")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-1))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            try
            {
                await _seeder.SeedProductsAsync(
                    laptop,
                    camera,
                    monitor);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&sortBy=name" +
                    $"&sortDirection=asc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination metadata
                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(3, result.TotalCount);

                // Assert: Expected product order
                var expectedIds = new[]
                {
            camera.ProductId,
            laptop.ProductId,
            monitor.ProductId
        };

                var actualIds = result.Items
                    .Select(p => p.ProductId)
                    .ToArray();

                Assert.Equal(expectedIds, actualIds);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: laptop.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: laptop.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: camera.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: camera.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: monitor.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: monitor.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithNameDescending_ReturnsProductsInDescendingOrder()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestNameDesc-{Guid.NewGuid():N}";

            var timestamp = DateTime.UtcNow;

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var laptop = new ProductTestDataBuilder()
                .WithName($"{search} Laptop")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-3))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var camera = new ProductTestDataBuilder()
                .WithName($"{search} Camera")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-2))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var monitor = new ProductTestDataBuilder()
                .WithName($"{search} Monitor")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-1))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            try
            {
                await _seeder.SeedProductsAsync(
                    laptop,
                    camera,
                    monitor);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&sortBy=name" +
                    $"&sortDirection=desc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Pagination metadata
                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(3, result.TotalCount);

                // Assert: Exact collection order
                Assert.Collection(
                    result.Items,

                    item =>
                    {
                        Assert.Equal(
                            monitor.ProductId,
                            item.ProductId);

                        Assert.Equal(
                            monitor.Name,
                            item.Name);
                    },

                    item =>
                    {
                        Assert.Equal(
                            laptop.ProductId,
                            item.ProductId);

                        Assert.Equal(
                            laptop.Name,
                            item.Name);
                    },

                    item =>
                    {
                        Assert.Equal(
                            camera.ProductId,
                            item.ProductId);

                        Assert.Equal(
                            camera.Name,
                            item.Name);
                    });
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: laptop.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: laptop.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: camera.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: camera.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: monitor.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: monitor.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }


        [Fact]
        public async Task GetProducts_WithPriceAscending_ReturnsProductsInAscendingOrder()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestPriceAsc-{Guid.NewGuid():N}";
            var timestamp = DateTime.UtcNow;

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var productA = new ProductTestDataBuilder()
                .WithName($"{search} Product A")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-3))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productB = new ProductTestDataBuilder()
                .WithName($"{search} Product B")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-2))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productC = new ProductTestDataBuilder()
                .WithName($"{search} Product C")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-1))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            productA.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .Build());

            productA.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(250m)
                    .Build());

            productB.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(500m)
                    .Build());

            productB.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(100m)
                    .Build());

            productC.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(350m)
                    .Build());

            productC.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(300m)
                    .Build());

            productC.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(50m)
                    .WithActiveStatus(false)
                    .Build());

            try
            {
                await _seeder.SeedProductsAsync(
                    productA,
                    productB,
                    productC);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&sortBy=price" +
                    $"&sortDirection=asc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(3, result.TotalCount);

                // Assert: Exact order and calculated prices
                Assert.Collection(
                    result.Items,

                    item =>
                    {
                        Assert.Equal(productB.ProductId, item.ProductId);
                        Assert.Equal(100m, item.PriceFrom);
                    },

                    item =>
                    {
                        Assert.Equal(productA.ProductId, item.ProductId);
                        Assert.Equal(200m, item.PriceFrom);
                    },

                    item =>
                    {
                        Assert.Equal(productC.ProductId, item.ProductId);
                        Assert.Equal(300m, item.PriceFrom);
                    });
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: productA.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productA.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productB.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productB.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productC.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productC.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithPriceDescending_ReturnsProductsInDescendingOrder()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestPriceDesc-{Guid.NewGuid():N}";
            var timestamp = DateTime.UtcNow;

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var productA = new ProductTestDataBuilder()
                .WithName($"{search} Product A")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-3))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productB = new ProductTestDataBuilder()
                .WithName($"{search} Product B")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-2))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productC = new ProductTestDataBuilder()
                .WithName($"{search} Product C")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-1))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            productA.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .Build());

            productA.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(250m)
                    .Build());

            productB.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(500m)
                    .Build());

            productB.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(100m)
                    .Build());

            productC.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(350m)
                    .Build());

            productC.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(300m)
                    .Build());

            productC.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(50m)
                    .WithActiveStatus(false)
                    .Build());

            try
            {
                await _seeder.SeedProductsAsync(
                    productA,
                    productB,
                    productC);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&sortBy=price" +
                    $"&sortDirection=desc");

                // Assert
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(3, result.TotalCount);

                Assert.Collection(
                    result.Items,

                    item =>
                    {
                        Assert.Equal(productC.ProductId, item.ProductId);
                        Assert.Equal(300m, item.PriceFrom);
                    },

                    item =>
                    {
                        Assert.Equal(productA.ProductId, item.ProductId);
                        Assert.Equal(200m, item.PriceFrom);
                    },

                    item =>
                    {
                        Assert.Equal(productB.ProductId, item.ProductId);
                        Assert.Equal(100m, item.PriceFrom);
                    });
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: productA.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productA.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productB.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productB.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productC.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productC.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WhenProductsHaveNoActivePrices_SortsThemLast()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestNullPriceSort-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            // Product with an active price
            var pricedProduct = new ProductTestDataBuilder()
                .WithName($"{search} Priced Product")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            pricedProduct.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .WithActiveStatus(true)
                    .Build());

            // Product without variants
            var productWithoutVariants = new ProductTestDataBuilder()
                .WithName($"{search} No Variants")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            // Product with only inactive variants
            var productWithInactiveVariants = new ProductTestDataBuilder()
                .WithName($"{search} Inactive Variants")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            productWithInactiveVariants.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(50m)
                    .WithActiveStatus(false)
                    .Build());

            try
            {
                await _seeder.SeedProductsAsync(
                    pricedProduct,
                    productWithoutVariants,
                    productWithInactiveVariants);

                var directions = new[] { "asc", "desc" };

                foreach (var direction in directions)
                {
                    // Act
                    using var response = await client.GetAsync(
                        $"/api/products?pageNumber=1" +
                        $"&pageSize=10" +
                        $"&search={Uri.EscapeDataString(search)}" +
                        $"&sortBy=price" +
                        $"&sortDirection={direction}");

                    // Assert: HTTP response
                    var responseBody = await response.Content
                        .ReadAsStringAsync();

                    Assert.True(
                        response.StatusCode == HttpStatusCode.OK,
                        $"Sorting direction: {direction}. " +
                        $"Expected HTTP 200 OK, " +
                        $"but received {(int)response.StatusCode}. " +
                        $"Response body: {responseBody}");

                    var result = await response.Content
                        .ReadFromJsonAsync<
                            PagedResult<ProductListItemResponse>>();

                    Assert.NotNull(result);

                    Assert.Equal(1, result.PageNumber);
                    Assert.Equal(10, result.PageSize);
                    Assert.Equal(3, result.TotalCount);

                    Assert.Equal(3, result.Items.Count());

                    // Assert: Product with active price is first
                    var firstProduct = result.Items.First();

                    Assert.Equal(
                        pricedProduct.ProductId,
                        firstProduct.ProductId);

                    Assert.Equal(200m, firstProduct.PriceFrom);

                    // Assert: Remaining products have null prices
                    var remainingProducts = result.Items
                        .Skip(1)
                        .ToList();

                    Assert.Equal(2, remainingProducts.Count);

                    Assert.All(
                        remainingProducts,
                        item => Assert.Null(item.PriceFrom));

                    // Assert: Both unpriced products are returned
                    Assert.Contains(remainingProducts, item =>
                        item.ProductId ==
                        productWithoutVariants.ProductId);

                    Assert.Contains(remainingProducts, item =>
                        item.ProductId ==
                        productWithInactiveVariants.ProductId);
                }
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: pricedProduct.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: pricedProduct.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productWithoutVariants.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productWithoutVariants.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productWithInactiveVariants.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productWithInactiveVariants.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithCreatedAtAscending_ReturnsOldestProductsFirst()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestCreatedAtAsc-{Guid.NewGuid():N}";
            var timestamp = DateTime.UtcNow;

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var productA = new ProductTestDataBuilder()
                .WithName($"{search} Product A")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-1))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productB = new ProductTestDataBuilder()
                .WithName($"{search} Product B")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-3))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productC = new ProductTestDataBuilder()
                .WithName($"{search} Product C")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-2))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            try
            {
                await _seeder.SeedProductsAsync(
                    productA,
                    productB,
                    productC);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=asc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(3, result.TotalCount);

                // Assert: Oldest to newest
                var expectedIds = new[]
                {
            productB.ProductId,
            productC.ProductId,
            productA.ProductId
        };

                var actualIds = result.Items
                    .Select(p => p.ProductId)
                    .ToArray();

                Assert.Equal(expectedIds, actualIds);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: productA.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productA.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productB.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productB.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productC.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productC.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }


        [Fact]
        public async Task GetProducts_WithCreatedAtDescending_ReturnsNewestProductsFirst()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestCreatedAtDesc-{Guid.NewGuid():N}";
            var timestamp = DateTime.UtcNow;

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var productA = new ProductTestDataBuilder()
                .WithName($"{search} Product A")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-1))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productB = new ProductTestDataBuilder()
                .WithName($"{search} Product B")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-3))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productC = new ProductTestDataBuilder()
                .WithName($"{search} Product C")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-2))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            try
            {
                await _seeder.SeedProductsAsync(
                    productA,
                    productB,
                    productC);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&sortBy=createdAt" +
                    $"&sortDirection=desc");

                // Assert
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(3, result.TotalCount);

                // Assert: Newest to oldest
                var expectedIds = new[]
                {
            productA.ProductId,
            productC.ProductId,
            productB.ProductId
        };

                var actualIds = result.Items
                    .Select(p => p.ProductId)
                    .ToArray();

                Assert.Equal(expectedIds, actualIds);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: productA.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productA.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productB.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productB.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productC.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productC.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WhenSortValuesAreEqual_UsesProductIdAsTieBreaker()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var suffix = Guid.NewGuid().ToString("N");
            var search = $"TestTieBreaker-{suffix}";

            // All products have the exact same timestamp
            var timestamp = DateTime.UtcNow;

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            // All products have the exact same name
            // but different unique slugs
            var productA = new ProductTestDataBuilder()
                .WithName(search)
                .WithSlug($"tie-a-{suffix}")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productB = new ProductTestDataBuilder()
                .WithName(search)
                .WithSlug($"tie-b-{suffix}")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productC = new ProductTestDataBuilder()
                .WithName(search)
                .WithSlug($"tie-c-{suffix}")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            // All products have the exact same active price
            productA.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .WithActiveStatus(true)
                    .Build());

            productB.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .WithActiveStatus(true)
                    .Build());

            productC.Variants.Add(
                new ProductVariantTestDataBuilder()
                    .WithPrice(200m)
                    .WithActiveStatus(true)
                    .Build());

            try
            {
                await _seeder.SeedProductsAsync(
                    productA,
                    productB,
                    productC);

                // Build expected sequences using generated IDs
                var productIds = new[]
                {
            productA.ProductId,
            productB.ProductId,
            productC.ProductId
        };

                var ascendingIds = productIds
                    .OrderBy(id => id)
                    .ToArray();

                var descendingIds = productIds
                    .OrderByDescending(id => id)
                    .ToArray();

                var sortFields = new[]
                {
            "name",
            "price",
            "createdAt"
        };

                var directions = new[]
                {
            "asc",
            "desc"
        };

                foreach (var sortBy in sortFields)
                {
                    foreach (var direction in directions)
                    {
                        // Act
                        using var response = await client.GetAsync(
                            $"/api/products?pageNumber=1" +
                            $"&pageSize=10" +
                            $"&search={Uri.EscapeDataString(search)}" +
                            $"&sortBy={sortBy}" +
                            $"&sortDirection={direction}");

                        // Assert: HTTP response
                        var responseBody = await response.Content
                            .ReadAsStringAsync();

                        Assert.True(
                            response.StatusCode == HttpStatusCode.OK,
                            $"SortBy: {sortBy}, " +
                            $"Direction: {direction}. " +
                            $"Response body: {responseBody}");

                        var result = await response.Content
                            .ReadFromJsonAsync<
                                PagedResult<ProductListItemResponse>>();

                        Assert.NotNull(result);

                        Assert.Equal(1, result.PageNumber);
                        Assert.Equal(10, result.PageSize);
                        Assert.Equal(3, result.TotalCount);

                        // CreatedAt descending is the only case
                        // that uses ProductId descending
                        var expectedIds =
                            sortBy == "createdAt" &&
                            direction == "desc"
                                ? descendingIds
                                : ascendingIds;

                        var actualIds = result.Items
                            .Select(p => p.ProductId)
                            .ToArray();

                        // Assert: Deterministic ordering
                        Assert.Equal(expectedIds, actualIds);

                        // Assert: Primary sort values
                        Assert.All(result.Items, item =>
                        {
                            Assert.Equal(search, item.Name);
                            Assert.Equal(200m, item.PriceFrom);
                        });
                    }
                }
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: productA.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productA.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productB.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productB.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productC.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productC.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithPagination_ReturnsCorrectProductsForEachPage()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestPagination-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var products = new[] { "E", "B", "D", "A", "C" }
                .Select(name => new ProductTestDataBuilder()
                    .WithName($"{search} Product {name}")
                    .WithActiveStatus(true)
                    .WithBrand(brand)
                    .WithCategory(category)
                    .Build())
                .ToArray();

            try
            {
                await _seeder.SeedProductsAsync(products);

                var expectedIds = products
                    .OrderBy(p => p.Name)
                    .Select(p => p.ProductId)
                    .ToArray();

                var url = $"/api/products?" +
                          $"pageSize=2" +
                          $"&search={Uri.EscapeDataString(search)}" +
                          $"&sortBy=name" +
                          $"&sortDirection=asc";

                // Act: Request the first page
                using var response1 = await client.GetAsync(
                    $"{url}&pageNumber=1");

                Assert.Equal(HttpStatusCode.OK, response1.StatusCode);

                var page1 = await response1.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(page1);

                // Assert: First page metadata
                Assert.Equal(1, page1.PageNumber);
                Assert.Equal(2, page1.PageSize);
                Assert.Equal(5, page1.TotalCount);

                // Assert: Products A and B
                Assert.Equal(
                    new[] { expectedIds[0], expectedIds[1] },
                    page1.Items.Select(p => p.ProductId).ToArray());

                // Act: Request the second page
                using var response2 = await client.GetAsync(
                    $"{url}&pageNumber=2");

                Assert.Equal(HttpStatusCode.OK, response2.StatusCode);

                var page2 = await response2.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(page2);

                // Assert: Second page metadata
                Assert.Equal(2, page2.PageNumber);
                Assert.Equal(2, page2.PageSize);
                Assert.Equal(5, page2.TotalCount);

                // Assert: Products C and D
                Assert.Equal(
                    new[] { expectedIds[2], expectedIds[3] },
                    page2.Items.Select(p => p.ProductId).ToArray());

                // Act: Request the third page
                using var response3 = await client.GetAsync(
                    $"{url}&pageNumber=3");

                Assert.Equal(HttpStatusCode.OK, response3.StatusCode);

                var page3 = await response3.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(page3);

                // Assert: Third page metadata
                Assert.Equal(3, page3.PageNumber);
                Assert.Equal(2, page3.PageSize);
                Assert.Equal(5, page3.TotalCount);

                // Assert: Only Product E remains
                var lastProduct = Assert.Single(page3.Items);

                Assert.Equal(expectedIds[4], lastProduct.ProductId);

                // Assert: Complete dataset across all pages
                var allReturnedIds = page1.Items
                    .Concat(page2.Items)
                    .Concat(page3.Items)
                    .Select(p => p.ProductId)
                    .ToArray();

                Assert.Equal(expectedIds, allReturnedIds);

                // Assert: No duplicated products
                Assert.Equal(
                    allReturnedIds.Length,
                    allReturnedIds.Distinct().Count());
            }
            finally
            {
                // Delete all products except the final one
                foreach (var product in products.Take(products.Length - 1))
                {
                    await _cleaner.CleanProductAsync(
                        productId: product.ProductId,
                        brandId: 0,
                        categoryId: 0,
                        productSlug: product.Slug,
                        brandSlug: null,
                        categorySlug: null);
                }

                // Delete final product and shared references
                var lastProduct = products.Last();

                await _cleaner.CleanProductAsync(
                    productId: lastProduct.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: lastProduct.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }
        [Fact]
        public async Task GetProducts_WhenPageExceedsAvailableResults_ReturnsEmptyPage()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestEmptyPage-{Guid.NewGuid():N}";

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var product = new ProductTestDataBuilder()
                .WithName(search)
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            try
            {
                await _seeder.SeedProductAsync(product);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=10" +
                    $"&pageSize=2" +
                    $"&search={Uri.EscapeDataString(search)}" +
                    $"&sortBy=name" +
                    $"&sortDirection=asc");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                // Assert: Requested pagination metadata
                Assert.Equal(10, result.PageNumber);
                Assert.Equal(2, result.PageSize);

                // Assert: Matching product still exists
                Assert.Equal(1, result.TotalCount);

                // Assert: No products available on page 10
                Assert.Empty(result.Items);
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: product.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: product.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithCombinedFiltersAndPagination_ReturnsCorrectResults()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var suffix = Guid.NewGuid().ToString("N");
            var search = $"Phone-{suffix}";

            var samsung = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var apple = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var mobiles = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var accessories = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            // Local function for constructing test products
            Product BuildProduct(
                string name,
                decimal price,
                Brand brand,
                Category category)
            {
                var product = new ProductTestDataBuilder()
                    .WithName(name)
                    .WithActiveStatus(true)
                    .WithBrand(brand)
                    .WithCategory(category)
                    .Build();

                product.Variants.Add(
                    new ProductVariantTestDataBuilder()
                        .WithPrice(price)
                        .WithActiveStatus(true)
                        .Build());

                return product;
            }

            // Matching products
            var productA = BuildProduct(
                $"{search} A", 400m, samsung, mobiles);

            var productB = BuildProduct(
                $"{search} B", 250m, samsung, mobiles);

            var productC = BuildProduct(
                $"{search} C", 350m, samsung, mobiles);

            // Wrong Brand
            var productD = BuildProduct(
                $"{search} D", 300m, apple, mobiles);

            // Wrong Category
            var productE = BuildProduct(
                $"{search} E", 300m, samsung, accessories);

            // Above maximum price
            var productF = BuildProduct(
                $"{search} F", 600m, samsung, mobiles);

            // Does not match the search
            var productG = BuildProduct(
                $"Laptop-{suffix}", 300m, samsung, mobiles);

            // Below minimum price
            var productH = BuildProduct(
                $"{search} H", 100m, samsung, mobiles);

            var products = new[]
            {
        productA,
        productB,
        productC,
        productD,
        productE,
        productF,
        productG,
        productH
    };

            try
            {
                await _seeder.SeedProductsAsync(products);

                var url = $"/api/products?pageSize=2" +
                          $"&search={Uri.EscapeDataString(search)}" +
                          $"&brandId={samsung.BrandId}" +
                          $"&categoryId={mobiles.CategoryId}" +
                          $"&minPrice=200" +
                          $"&maxPrice=500" +
                          $"&sortBy=price" +
                          $"&sortDirection=asc";

                // Act: Request first page
                using var response1 = await client.GetAsync(
                    $"{url}&pageNumber=1");

                var responseBody1 = await response1.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response1.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK. " +
                    $"Response body: {responseBody1}");

                var page1 = await response1.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(page1);

                // Assert: First page metadata
                Assert.Equal(1, page1.PageNumber);
                Assert.Equal(2, page1.PageSize);
                Assert.Equal(3, page1.TotalCount);

                // Assert: Correct products and order
                Assert.Collection(
                    page1.Items,

                    item =>
                    {
                        Assert.Equal(productB.ProductId, item.ProductId);
                        Assert.Equal(250m, item.PriceFrom);
                    },

                    item =>
                    {
                        Assert.Equal(productC.ProductId, item.ProductId);
                        Assert.Equal(350m, item.PriceFrom);
                    });

                // Act: Request second page
                using var response2 = await client.GetAsync(
                    $"{url}&pageNumber=2");

                var responseBody2 = await response2.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response2.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK. " +
                    $"Response body: {responseBody2}");

                var page2 = await response2.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(page2);

                // Assert: Second page metadata
                Assert.Equal(2, page2.PageNumber);
                Assert.Equal(2, page2.PageSize);
                Assert.Equal(3, page2.TotalCount);

                // Assert: Remaining matching product
                var lastProduct = Assert.Single(page2.Items);

                Assert.Equal(
                    productA.ProductId,
                    lastProduct.ProductId);

                Assert.Equal(400m, lastProduct.PriceFrom);

                // Combine the two pages
                var allReturnedProducts = page1.Items
                    .Concat(page2.Items)
                    .ToArray();

                // Assert: Complete matching dataset
                Assert.Equal(
                    new[]
                    {
                productB.ProductId,
                productC.ProductId,
                productA.ProductId
                    },
                    allReturnedProducts
                        .Select(p => p.ProductId)
                        .ToArray());

                // Assert: All products satisfy catalog filters
                Assert.All(allReturnedProducts, item =>
                {
                    Assert.Equal(samsung.BrandId, item.BrandId);

                    Assert.Equal(mobiles.CategoryId, item.CategoryId);

                    Assert.Contains(search, item.Name);

                    Assert.NotNull(item.PriceFrom);

                    Assert.InRange(
                        item.PriceFrom.Value,
                        200m,
                        500m);
                });
            }
            finally
            {
                // Delete products while preserving shared references
                foreach (var product in products)
                {
                    var deleteApple = product == productD;

                    var deleteAccessories = product == productE;

                    var isLastProduct = product == productH;

                    await _cleaner.CleanProductAsync(
                        productId: product.ProductId,

                        brandId: deleteApple
                            ? apple.BrandId
                            : isLastProduct
                                ? samsung.BrandId
                                : 0,

                        categoryId: deleteAccessories
                            ? accessories.CategoryId
                            : isLastProduct
                                ? mobiles.CategoryId
                                : 0,

                        productSlug: product.Slug,

                        brandSlug: deleteApple
                            ? apple.Slug
                            : isLastProduct
                                ? samsung.Slug
                                : null,

                        categorySlug: deleteAccessories
                            ? accessories.Slug
                            : isLastProduct
                                ? mobiles.Slug
                                : null);
                }
            }
        }

        [Fact]
        public async Task GetProducts_WithUnnormalizedQuery_NormalizesAndReturnsMatchingProducts()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var search = $"TestNormalization-{Guid.NewGuid():N}";

            var timestamp = DateTime.UtcNow;

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var laptop = new ProductTestDataBuilder()
                .WithName($"{search} Laptop")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-1))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var camera = new ProductTestDataBuilder()
                .WithName($"{search} Camera")
                .WithActiveStatus(true)
                .WithTimestamp(timestamp.AddDays(-2))
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            try
            {
                await _seeder.SeedProductsAsync(
                    laptop,
                    camera);

                var rawSearch = $"  {search}  ";

                var rawSortBy = " NAME ";

                var rawSortDirection = " ASC ";

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&search={Uri.EscapeDataString(rawSearch)}" +
                    $"&sortBy={Uri.EscapeDataString(rawSortBy)}" +
                    $"&sortDirection={Uri.EscapeDataString(rawSortDirection)}");

                // Assert: HTTP response
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Expected HTTP 200 OK, " +
                    $"but received {(int)response.StatusCode}. " +
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                Assert.Equal(1, result.PageNumber);
                Assert.Equal(10, result.PageSize);
                Assert.Equal(2, result.TotalCount);

                // Assert: Alphabetical ascending order
                Assert.Equal(
                    new[]
                    {
                camera.ProductId,
                laptop.ProductId
                    },
                    result.Items
                        .Select(p => p.ProductId)
                        .ToArray());
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: laptop.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: laptop.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: camera.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: camera.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

        [Fact]
        public async Task GetProducts_WithWhitespaceSearch_IgnoresSearchFilter()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var brand = new BrandTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var category = new CategoryTestDataBuilder()
                .WithActiveStatus(true)
                .Build();

            var productA = new ProductTestDataBuilder()
                .WithName("Camera")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            var productB = new ProductTestDataBuilder()
                .WithName("Laptop")
                .WithActiveStatus(true)
                .WithBrand(brand)
                .WithCategory(category)
                .Build();

            try
            {
                await _seeder.SeedProductsAsync(
                    productA,
                    productB);

                // Act
                using var response = await client.GetAsync(
                    $"/api/products?pageNumber=1" +
                    $"&pageSize=10" +
                    $"&brandId={brand.BrandId}" +
                    $"&search={Uri.EscapeDataString("   ")}" +
                    $"&sortBy=name" +
                    $"&sortDirection=asc");

                // Assert
                var responseBody = await response.Content
                    .ReadAsStringAsync();

                Assert.True(
                    response.StatusCode == HttpStatusCode.OK,
                    $"Response body: {responseBody}");

                var result = await response.Content
                    .ReadFromJsonAsync<
                        PagedResult<ProductListItemResponse>>();

                Assert.NotNull(result);

                Assert.Equal(2, result.TotalCount);

                Assert.Equal(
                    new[]
                    {
                productA.ProductId,
                productB.ProductId
                    },
                    result.Items
                        .Select(p => p.ProductId)
                        .ToArray());
            }
            finally
            {
                await _cleaner.CleanProductAsync(
                    productId: productA.ProductId,
                    brandId: 0,
                    categoryId: 0,
                    productSlug: productA.Slug,
                    brandSlug: null,
                    categorySlug: null);

                await _cleaner.CleanProductAsync(
                    productId: productB.ProductId,
                    brandId: brand.BrandId,
                    categoryId: category.CategoryId,
                    productSlug: productB.Slug,
                    brandSlug: brand.Slug,
                    categorySlug: category.Slug);
            }
        }

       
        
    }
}

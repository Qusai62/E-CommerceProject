using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce.IntegrationTests.Cleaners
{
    public sealed class TestDataCleaner
    {
        private readonly IServiceProvider _services;

        public TestDataCleaner(IServiceProvider services)
        {
            _services = services;
        }

        public async Task CleanProductAsync(
            long productId,
            long brandId,
            long categoryId,
            string productSlug,
            string? brandSlug,
            string? categorySlug)
        {
            await using var scope =
                _services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();
            // Identify the products belonging to this test
            var productIds = db.Products
                .Where(p =>
                    (productId > 0 && p.ProductId == productId) ||
                    p.Slug == productSlug)
                .Select(p => p.ProductId);

            // Identify their variants
            var variantIds = db.ProductVariants
                .Where(v => productIds.Contains(v.ProductId))
                .Select(v => v.ProductVariantId);

            // Step 1: Delete Inventory
            await db.Inventories
                .Where(i => variantIds.Contains(i.ProductVariantId))
                .ExecuteDeleteAsync();

            // Step 2: Delete Product Variants
            await db.ProductVariants
                .Where(v => productIds.Contains(v.ProductId))
                .ExecuteDeleteAsync();

            // Step 1: Delete the product
            await db.Products
                .Where(p =>
                    (productId > 0 &&
                     p.ProductId == productId) ||
                    p.Slug == productSlug)
                .ExecuteDeleteAsync();

            // Step 2: Delete the test brand, if created
            if (brandId > 0 ||
                !string.IsNullOrWhiteSpace(brandSlug))
            {
                await db.Brands
                    .Where(b =>
                        (brandId > 0 &&
                         b.BrandId == brandId) ||
                        (brandSlug != null &&
                         b.Slug == brandSlug))
                    .ExecuteDeleteAsync();
            }

            // Step 3: Delete the test category, if created
            if (categoryId > 0 ||
                !string.IsNullOrWhiteSpace(categorySlug))
            {
                await db.Categories
                    .Where(c =>
                        (categoryId > 0 &&
                         c.CategoryId == categoryId) ||
                        (categorySlug != null &&
                         c.Slug == categorySlug))
                    .ExecuteDeleteAsync();
            }
        }
    }
}

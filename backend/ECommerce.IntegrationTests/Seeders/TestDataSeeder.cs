using ECommerce.Domain.Catalog;
using ECommerce.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce.IntegrationTests.Seeders
{
    public sealed class TestDataSeeder
    {
        private readonly IServiceProvider _services;

        public TestDataSeeder(IServiceProvider services)
        {
            _services = services;
        }

        public async Task SeedProductAsync(Product product)
        {
            await using var scope =
                _services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            db.Products.Add(product);

            await db.SaveChangesAsync();
        }
        public async Task SeedProductsAsync(params Product[] products)
        {
            await using var scope =
                _services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            db.Products.AddRange(products);

            await db.SaveChangesAsync();
        }
    }
}

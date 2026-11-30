using ECommerce.Domain.Catalog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce.IntegrationTests.Builders
{
    public sealed class ProductTestDataBuilder
    {
        private string? _name;

        private string? _slug;

        private string _description = "Test product description";

        private bool _isActive = false;

        private DateTime _timestamp = DateTime.UtcNow;

        private Brand? _brand;

        private Category? _category;

        public ProductTestDataBuilder WithName(string name)
        {
            _name = name;

            return this;
        }

        public ProductTestDataBuilder WithSlug(string slug)
        {
            _slug = slug;

            return this;
        }

        public ProductTestDataBuilder WithDescription(string description)
        {
            _description = description;

            return this;
        }

        public ProductTestDataBuilder WithActiveStatus(bool isActive)
        {
            _isActive = isActive;

            return this;
        }

        public ProductTestDataBuilder WithTimestamp(DateTime timestamp)
        {
            _timestamp = timestamp;

            return this;
        }

        public ProductTestDataBuilder WithBrand(Brand? brand)
        {
            _brand = brand;

            return this;
        }

        public ProductTestDataBuilder WithCategory(Category? category)
        {
            _category = category;

            return this;
        }

        public Product Build()
        {
            var suffix = Guid.NewGuid().ToString("N");

            return new Product
            {
                Name = _name ?? $"Test Product {suffix}",

                Slug = _slug ?? $"test-product-{suffix}",

                Description = _description,

                IsActive = _isActive,

                Brand = _brand,

                Category = _category,

                CreatedAtUtc = _timestamp,

                UpdatedAtUtc = _timestamp
            };
        }
    }
}

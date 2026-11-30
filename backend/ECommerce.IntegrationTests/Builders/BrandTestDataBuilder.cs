using ECommerce.Domain.Catalog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce.IntegrationTests.Builders
{
    public sealed class BrandTestDataBuilder
    {
        private string? _name;

        private string? _slug;

        private bool _isActive = true;

        private DateTime _timestamp = DateTime.UtcNow;

        public BrandTestDataBuilder WithName(string name)
        {
            _name = name;

            return this;
        }

        public BrandTestDataBuilder WithSlug(string slug)
        {
            _slug = slug;

            return this;
        }

        public BrandTestDataBuilder WithActiveStatus(bool isActive)
        {
            _isActive = isActive;

            return this;
        }

        public BrandTestDataBuilder WithTimestamp(DateTime timestamp)
        {
            _timestamp = timestamp;

            return this;
        }

        public Brand Build()
        {
            var suffix = Guid.NewGuid().ToString("N");

            return new Brand
            {
                Name = _name ?? $"Test Brand {suffix}",

                Slug = _slug ?? $"test-brand-{suffix}",

                IsActive = _isActive,

                CreatedAtUtc = _timestamp,

                UpdatedAtUtc = _timestamp
            };
        }
    }
}

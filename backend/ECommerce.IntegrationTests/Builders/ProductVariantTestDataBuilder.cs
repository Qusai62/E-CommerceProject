using ECommerce.Domain.Catalog;
using ECommerce.Domain.InventoryManagement;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce.IntegrationTests.Builders
{
    public sealed class ProductVariantTestDataBuilder
    {
        private string? _sku;

        private decimal _price = 100m;

        private bool _isActive = true;

        private DateTime _timestamp = DateTime.UtcNow;

        public ProductVariantTestDataBuilder WithSku(string sku)
        {
            _sku = sku;

            return this;
        }

        public ProductVariantTestDataBuilder WithPrice(decimal price)
        {
            _price = price;

            return this;
        }

        public ProductVariantTestDataBuilder WithActiveStatus(bool isActive)
        {
            _isActive = isActive;

            return this;
        }

        public ProductVariantTestDataBuilder WithTimestamp(DateTime timestamp)
        {
            _timestamp = timestamp;

            return this;
        }

        public ProductVariant Build()
        {
            return new ProductVariant
            {
                Sku = _sku ?? Guid.NewGuid().ToString("N"),

                Price = _price,

                IsActive = _isActive,

                CreatedAtUtc = _timestamp,

                UpdatedAtUtc = _timestamp,

                Inventory = new Inventory
                {
                    OnHandQuantity = 0,
                    CreatedAtUtc = _timestamp,
                    UpdatedAtUtc = _timestamp
                }
            };
        }
    }
}

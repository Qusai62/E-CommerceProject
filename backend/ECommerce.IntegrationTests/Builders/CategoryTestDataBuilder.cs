using ECommerce.Domain.Catalog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce.IntegrationTests.Builders
{
    public sealed class CategoryTestDataBuilder
    {
        private string? _name;

        private string? _slug;

        private bool _isActive = true;

        private int _sortOrder = 0;

        private DateTime _timestamp = DateTime.UtcNow;

        private Category? _parentCategory;

        public CategoryTestDataBuilder WithName(string name)
        {
            _name = name;

            return this;
        }

        public CategoryTestDataBuilder WithSlug(string slug)
        {
            _slug = slug;

            return this;
        }

        public CategoryTestDataBuilder WithActiveStatus(bool isActive)
        {
            _isActive = isActive;

            return this;
        }

        public CategoryTestDataBuilder WithSortOrder(int sortOrder)
        {
            _sortOrder = sortOrder;

            return this;
        }

        public CategoryTestDataBuilder WithTimestamp(DateTime timestamp)
        {
            _timestamp = timestamp;

            return this;
        }

        public CategoryTestDataBuilder WithParentCategory(Category? parent)
        {
            _parentCategory = parent;

            return this;
        }

        public Category Build()
        {
            var suffix = Guid.NewGuid().ToString("N");

            return new Category
            {
                Name = _name ?? $"Test Category {suffix}",

                Slug = _slug ?? $"test-category-{suffix}",

                IsActive = _isActive,

                SortOrder = _sortOrder,

                ParentCategory = _parentCategory,

                CreatedAtUtc = _timestamp,

                UpdatedAtUtc = _timestamp
            };
        }
    }
}
  
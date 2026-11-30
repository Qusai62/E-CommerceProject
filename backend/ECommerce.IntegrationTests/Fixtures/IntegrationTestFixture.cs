using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce.IntegrationTests.Fixtures
{
    public sealed class IntegrationTestFixture : IAsyncLifetime
    {
        public CustomWebApplicationFactory Factory { get; }
            = new CustomWebApplicationFactory();

        public async Task InitializeAsync()
        {
            await Factory.InitializeDatabaseAsync();
        }

        public async Task DisposeAsync()
        {
            await Factory.DisposeAsync();
        }
    }
}

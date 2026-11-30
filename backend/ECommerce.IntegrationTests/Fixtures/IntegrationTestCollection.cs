using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce.IntegrationTests.Fixtures
{
    [CollectionDefinition("Integration Tests")]
    public class IntegrationTestCollection//is an xUnit interface that allows multiple test classes belonging to the same test collection to share one fixture instance
    : ICollectionFixture<IntegrationTestFixture>  //This tells xUnit that the collection requires one shared instance of IntegrationTestFixture.

    {
    }
}

using ECommerce.Infrastructure.Persistence;
using ECommerce.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
namespace ECommerce.IntegrationTests.Database
{
    [Collection("Integration Tests")]
    public class DatabaseInitializationTests
    {
        private readonly CustomWebApplicationFactory _factory;

        public DatabaseInitializationTests(
            IntegrationTestFixture fixture)
        {
            _factory = fixture.Factory;
        }

        [Fact]
        public async Task InitializeDatabase_ShouldApplyMigrations()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // Act
            var pendingMigrations = await dbContext.Database
                .GetPendingMigrationsAsync();

            var appliedMigrations = await dbContext.Database
                .GetAppliedMigrationsAsync();

            // Assert
            Assert.Empty(pendingMigrations);

            Assert.NotEmpty(appliedMigrations);
        }
    }
}

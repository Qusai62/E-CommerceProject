using ECommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net.Http.Json;
using static System.Net.Mime.MediaTypeNames;

namespace ECommerce.IntegrationTests.Fixtures
{
    //We want the test code itself to be able to start the application, communicate with it, verify its behavior and eventually shut it down.
    //This is the:WebApplicationFactory \
    //Host:The application's running environment
    //TestServer:The server that processes test HTTP requests
    public class CustomWebApplicationFactory
        : WebApplicationFactory<Program>//This is a class provided by the NuGet package:Microsoft.AspNetCore.Mvc.Testing
    {
        private const string TestOwnerEmail =
    "owner@example.test";

        private const string TestOwnerPassword =
            "TestOwner@2026!";
        public CustomWebApplicationFactory()
        {
            ClientOptions.BaseAddress = new Uri("https://localhost");

            ClientOptions.AllowAutoRedirect = false;

            ClientOptions.HandleCookies = true;
        }
        //Why new DataBase bec if we have an delete API we want now to delete from real DataBase
        //Both databases are on your local SQL Server Express instance, but they're logically separate.

        //Why use SQL Server instead of EF Core InMemory?
        //Because our production application uses SQL Server.
        //Your database has foreign keys, unique constraints, check constraints, transactions, and RowVersion.
        //EF Core InMemory doesn't reproduce SQL Server's relational behavior.A query may work in memory but fail when EF Core translates it to SQL
        private const string TestConnectionString =
            @"Server=localhost\SQLEXPRESS;Database=ECommerceIntegrationTestsDb;Trusted_Connection=True;TrustServerCertificate=True;";

        protected override void ConfigureWebHost(IWebHostBuilder builder)//The Host is responsible for the application's runtime infrastructure.
                                                                         //It coordinates configuration, dependency injection, logging, application startup, shutdown and hosted services.
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureAppConfiguration((context, config) => //Allows the factory to supply testing-specific configuration.
            {
                //This is the mechanism that redirects your application from its normal database to the integration test database.
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] =
                            TestConnectionString,
                        ["BootstrapOwner:Email"] =
                   TestOwnerEmail,

                        ["BootstrapOwner:Password"] =
                    TestOwnerPassword

                    });
            });
        }

        public async Task InitializeDatabaseAsync()
        {
            // Start the application using the test configuration.
            //Starts the test host and creates an HTTP client
            _ = CreateClient();

            // Create a Dependency Injection scope.
             using var scope = Services.CreateScope();

            // Resolve the ApplicationDbContext.
            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // Verify the database name before applying migrations.
            var databaseName =
                dbContext.Database.GetDbConnection().Database;

            if (!string.Equals(
                databaseName,
                "ECommerceIntegrationTestsDb",
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Unsafe database target: {databaseName}");
            }

            // Apply pending EF Core migrations.
            await dbContext.Database.MigrateAsync();
        }

        public async Task<HttpClient> CreateCsrfClientAsync()
        {
            var client = CreateClient();

            try
            {
                await RefreshCsrfTokenAsync(client);

                return client;
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }
        private async Task RefreshCsrfTokenAsync(HttpClient client)
        {
            // Remove the previous request token
            client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");

            using var response = await client.GetAsync(
                "/api/security/csrf");

            response.EnsureSuccessStatusCode();

            var csrfResponse = await response.Content
                .ReadFromJsonAsync<CsrfTokenResponse>();

            if (string.IsNullOrWhiteSpace(csrfResponse?.RequestToken))
            {
                throw new InvalidOperationException(
                    "Failed to obtain the CSRF request token.");
            }

            client.DefaultRequestHeaders.Add(
                "X-CSRF-TOKEN",
                csrfResponse.RequestToken);
        }
        public async Task<HttpClient>
    CreateAuthenticatedStoreOwnerClientAsync()
        {
            // Step 1: Create client with anonymous CSRF token
            var client = await CreateCsrfClientAsync();

            try
            {
                // Step 2: Authenticate using the real login endpoint
                using var loginResponse = await client.PostAsJsonAsync(
                    "/api/auth/login",
                    new
                    {
                        Email = TestOwnerEmail,
                        Password = TestOwnerPassword
                    });

                if (!loginResponse.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(
                        $"StoreOwner login failed. " +
                        $"Status: {(int)loginResponse.StatusCode}");
                }

                // Step 3: Refresh CSRF token after authentication
                await RefreshCsrfTokenAsync(client);

                // Step 4: Verify authentication
                using var currentUserResponse = await client.GetAsync(
                    "/api/auth/me");

                currentUserResponse.EnsureSuccessStatusCode();

                var currentUser = await currentUserResponse.Content
                    .ReadFromJsonAsync<TestCurrentUserResponse>();

                // Step 5: Verify the StoreOwner role
                if (currentUser is null ||
                    currentUser.UserId == Guid.Empty ||
                    !currentUser.Roles.Contains("StoreOwner"))
                {
                    throw new InvalidOperationException(
                        "The test client is not authenticated as StoreOwner.");
                }

                // Step 6: Return authenticated client
                return client;
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }
        private sealed class TestCurrentUserResponse
        {
            public Guid UserId { get; set; }

            public string? Email { get; set; }

            public string[] Roles { get; set; } =
                Array.Empty<string>();
        }
        private sealed class CsrfTokenResponse
        {
            public string? RequestToken { get; set; }
        }
    }
   
}
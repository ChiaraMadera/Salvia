using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;

namespace Salvia.Api.IntegrationTests.Infrastructure;

public sealed class SalviaWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string SeedEmail = "owner@salvia.local";
    public const string SeedPassword = "SalviaTestPassword123!";
    public const string JwtSecret = "salvia-integration-test-super-secret-key-32bytes!";

    private readonly PostgreSqlContainer _postgresContainer = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("salvia_test")
        .WithUsername("salvia")
        .WithPassword("salvia_test_password")
        .Build();

    public string ConnectionString => _postgresContainer.GetConnectionString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            Dictionary<string, string?> overrides = new()
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                ["Jwt:Secret"] = JwtSecret,
                ["Jwt:Issuer"] = "salvia-api-test",
                ["Jwt:Audience"] = "salvia-client-test",
                ["Jwt:AccessTokenMinutes"] = "15",
                ["Jwt:RefreshTokenDays"] = "30",
                ["Cors:AllowedOrigin"] = "http://localhost:5173",
                ["Seed:Email"] = SeedEmail,
                ["Seed:Password"] = SeedPassword,
            };
            configBuilder.AddInMemoryCollection(overrides);
        });
    }

    public async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _postgresContainer.DisposeAsync();
        await base.DisposeAsync();
    }
}

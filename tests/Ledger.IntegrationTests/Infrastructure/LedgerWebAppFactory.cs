using Ledger.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Ledger.IntegrationTests.Infrastructure;

/// <summary>
/// Spins up a real PostgreSQL container via Testcontainers and bootstraps
/// the full ASP.NET Core pipeline against it.
///
/// Why this matters:
/// - Tests run against a real DB engine, not an in-memory fake.
/// - Validates SQL queries, migrations, EF configurations and constraints.
/// - Testcontainers manages the container lifecycle per test class.
/// </summary>
public sealed class LedgerWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("ledger_test")
        .WithUsername("postgres")
        .WithPassword("postgres_test")
        .Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the existing DbContext registration
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<LedgerDbContext>));

            if (descriptor is not null)
                services.Remove(descriptor);

            // Register against the Testcontainers Postgres instance
            services.AddDbContext<LedgerDbContext>(options =>
                options.UseNpgsql(_postgres.GetConnectionString()));

            // Ensure schema is created for tests
            using var scope = services.BuildServiceProvider().CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
            db.Database.Migrate();
        });

        builder.UseEnvironment("Test");
    }

    public new async Task DisposeAsync()
    {
        await _postgres.StopAsync();
    }
}

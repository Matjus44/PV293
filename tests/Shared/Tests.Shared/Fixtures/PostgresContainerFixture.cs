using Testcontainers.PostgreSql;
using Xunit;

namespace Tests.Shared.Fixtures;

/// <summary>
/// Provides a shared PostgreSQL container for integration tests.
/// Use with IClassFixture for class-level sharing or ICollectionFixture for cross-class sharing.
/// </summary>
public class PostgresContainerFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container;

    public PostgresContainerFixture()
    {
        _container = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("quality_control_test")
            .WithUsername("test")
            .WithPassword("test")
            .Build();
    }

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}

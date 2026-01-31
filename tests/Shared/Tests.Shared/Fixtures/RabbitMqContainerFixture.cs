using Testcontainers.RabbitMq;
using Xunit;

namespace Tests.Shared.Fixtures;

/// <summary>
/// Provides a shared RabbitMQ container for E2E tests that require real message broker.
/// Use with ICollectionFixture for cross-class sharing in E2E test scenarios.
/// </summary>
public class RabbitMqContainerFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _container;

    public RabbitMqContainerFixture()
    {
        _container = new RabbitMqBuilder()
            .WithImage("rabbitmq:4-management-alpine")
            .WithUsername("guest")
            .WithPassword("guest")
            .Build();
    }

    public string ConnectionString => _container.GetConnectionString();

    public string Host => _container.Hostname;

    public int Port => _container.GetMappedPublicPort(5672);

    public string Username => "guest";

    public string Password => "guest";

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}

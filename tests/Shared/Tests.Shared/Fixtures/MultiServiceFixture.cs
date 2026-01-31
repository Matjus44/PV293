using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Xunit;

namespace Tests.Shared.Fixtures;

/// <summary>
/// Orchestrates all 4 services with real PostgreSQL and RabbitMQ containers for E2E testing.
/// Provides HttpClients for each service and handles cross-service event propagation.
/// </summary>
public class MultiServiceFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgresContainer;
    private readonly RabbitMqContainer _rabbitMqContainer;

    private WebApplicationFactory<ProductService.Api.Program>? _productServiceFactory;
    private WebApplicationFactory<EquipmentService.Api.Program>? _equipmentServiceFactory;
    private WebApplicationFactory<InspectionService.Api.Program>? _inspectionServiceFactory;
    private WebApplicationFactory<NonConformanceService.Api.Program>? _nonConformanceServiceFactory;

    public MultiServiceFixture()
    {
        _postgresContainer = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("quality_control_e2e")
            .WithUsername("test")
            .WithPassword("test")
            .Build();

        _rabbitMqContainer = new RabbitMqBuilder()
            .WithImage("rabbitmq:4-management-alpine")
            .WithUsername("guest")
            .WithPassword("guest")
            .Build();
    }

    public string PostgresConnectionString => _postgresContainer.GetConnectionString();
    public string RabbitMqHost => _rabbitMqContainer.Hostname;
    public int RabbitMqPort => _rabbitMqContainer.GetMappedPublicPort(5672);

    public HttpClient ProductServiceClient => _productServiceFactory!.CreateClient();
    public HttpClient EquipmentServiceClient => _equipmentServiceFactory!.CreateClient();
    public HttpClient InspectionServiceClient => _inspectionServiceFactory!.CreateClient();
    public HttpClient NonConformanceServiceClient => _nonConformanceServiceFactory!.CreateClient();

    public async Task InitializeAsync()
    {
        // Start containers in parallel
        await Task.WhenAll(
            _postgresContainer.StartAsync(),
            _rabbitMqContainer.StartAsync()
        );

        // Create WebApplicationFactories with test configuration
        _productServiceFactory = CreateServiceFactory<ProductService.Api.Program>("product");
        _equipmentServiceFactory = CreateServiceFactory<EquipmentService.Api.Program>("equipment");
        _inspectionServiceFactory = CreateServiceFactory<InspectionService.Api.Program>("inspection");
        _nonConformanceServiceFactory = CreateServiceFactory<NonConformanceService.Api.Program>("ncr");
    }

    private WebApplicationFactory<TProgram> CreateServiceFactory<TProgram>(string schema)
        where TProgram : class
    {
        return new WebApplicationFactory<TProgram>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Database"] = $"{PostgresConnectionString};Search Path={schema}",
                        ["RabbitMQ:Host"] = RabbitMqHost,
                        ["RabbitMQ:Port"] = RabbitMqPort.ToString(),
                        ["RabbitMQ:Username"] = "guest",
                        ["RabbitMQ:Password"] = "guest"
                    });
                });
            });
    }

    public async Task DisposeAsync()
    {
        _productServiceFactory?.Dispose();
        _equipmentServiceFactory?.Dispose();
        _inspectionServiceFactory?.Dispose();
        _nonConformanceServiceFactory?.Dispose();

        await Task.WhenAll(
            _postgresContainer.DisposeAsync().AsTask(),
            _rabbitMqContainer.DisposeAsync().AsTask()
        );
    }

    /// <summary>
    /// Waits for event propagation between services.
    /// Use this after an operation that triggers events to allow consumers to process them.
    /// </summary>
    public static async Task WaitForEventPropagation(int milliseconds = 500)
    {
        await Task.Delay(milliseconds);
    }

    /// <summary>
    /// Polls a condition until it returns true or timeout is reached.
    /// Useful for waiting on eventually consistent state after event processing.
    /// </summary>
    public static async Task<bool> WaitForCondition(
        Func<Task<bool>> condition,
        TimeSpan? timeout = null,
        TimeSpan? pollingInterval = null)
    {
        var timeoutValue = timeout ?? TimeSpan.FromSeconds(10);
        var intervalValue = pollingInterval ?? TimeSpan.FromMilliseconds(100);
        var deadline = DateTime.UtcNow + timeoutValue;

        while (DateTime.UtcNow < deadline)
        {
            if (await condition())
            {
                return true;
            }
            await Task.Delay(intervalValue);
        }

        return false;
    }
}

/// <summary>
/// Collection definition for E2E tests that share the MultiServiceFixture.
/// </summary>
[CollectionDefinition("E2E Tests")]
public class E2ETestCollection : ICollectionFixture<MultiServiceFixture>
{
}

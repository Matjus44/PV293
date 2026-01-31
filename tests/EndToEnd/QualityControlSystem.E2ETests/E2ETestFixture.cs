using EquipmentService.Api.Infrastructure;
using InspectionService.Api.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NonConformanceService.Api.Infrastructure;
using ProductService.Api.Infrastructure;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Xunit;

namespace QualityControlSystem.E2ETests;

/// <summary>
/// End-to-end test fixture that orchestrates all 4 services with real PostgreSQL and RabbitMQ containers.
/// Tests event propagation across services through the actual message broker.
/// </summary>
public class E2ETestFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgresContainer;
    private readonly RabbitMqContainer _rabbitMqContainer;

    private WebApplicationFactory<ProductService.Api.Program>? _productServiceFactory;
    private WebApplicationFactory<EquipmentService.Api.Program>? _equipmentServiceFactory;
    private WebApplicationFactory<InspectionService.Api.Program>? _inspectionServiceFactory;
    private WebApplicationFactory<NonConformanceService.Api.Program>? _nonConformanceServiceFactory;

    public E2ETestFixture()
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

    public IServiceProvider ProductServiceProvider => _productServiceFactory!.Services;
    public IServiceProvider EquipmentServiceProvider => _equipmentServiceFactory!.Services;
    public IServiceProvider InspectionServiceProvider => _inspectionServiceFactory!.Services;
    public IServiceProvider NonConformanceServiceProvider => _nonConformanceServiceFactory!.Services;

    public async Task InitializeAsync()
    {
        // Start containers in parallel
        await Task.WhenAll(
            _postgresContainer.StartAsync(),
            _rabbitMqContainer.StartAsync()
        );

        // Create schemas in the database
        await CreateSchemas();

        // Create WebApplicationFactories with test configuration
        _productServiceFactory = CreateProductServiceFactory();
        _equipmentServiceFactory = CreateEquipmentServiceFactory();
        _inspectionServiceFactory = CreateInspectionServiceFactory();
        _nonConformanceServiceFactory = CreateNonConformanceServiceFactory();

        // Trigger service initialization and apply migrations
        await InitializeServices();
    }

    private async Task CreateSchemas()
    {
        await using var connection = new Npgsql.NpgsqlConnection(PostgresConnectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE SCHEMA IF NOT EXISTS product;
            CREATE SCHEMA IF NOT EXISTS equipment;
            CREATE SCHEMA IF NOT EXISTS inspection;
            CREATE SCHEMA IF NOT EXISTS ncr;
            """;
        await command.ExecuteNonQueryAsync();
    }

    private WebApplicationFactory<ProductService.Api.Program> CreateProductServiceFactory()
    {
        return new WebApplicationFactory<ProductService.Api.Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Database"] = PostgresConnectionString,
                        ["RabbitMQ:Host"] = RabbitMqHost,
                        ["RabbitMQ:Port"] = RabbitMqPort.ToString(),
                        ["RabbitMQ:Username"] = "guest",
                        ["RabbitMQ:Password"] = "guest"
                    });
                });
            });
    }

    private WebApplicationFactory<EquipmentService.Api.Program> CreateEquipmentServiceFactory()
    {
        return new WebApplicationFactory<EquipmentService.Api.Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Database"] = PostgresConnectionString,
                        ["RabbitMQ:Host"] = RabbitMqHost,
                        ["RabbitMQ:Port"] = RabbitMqPort.ToString(),
                        ["RabbitMQ:Username"] = "guest",
                        ["RabbitMQ:Password"] = "guest"
                    });
                });
                builder.ConfigureServices(services =>
                {
                    // Remove hosted service for testing
                    var hostedServiceDescriptor = services.SingleOrDefault(
                        d => d.ImplementationType?.Name == "CalibrationExpiryCheckerService");
                    if (hostedServiceDescriptor != null)
                    {
                        services.Remove(hostedServiceDescriptor);
                    }
                });
            });
    }

    private WebApplicationFactory<InspectionService.Api.Program> CreateInspectionServiceFactory()
    {
        return new WebApplicationFactory<InspectionService.Api.Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Database"] = PostgresConnectionString,
                        ["RabbitMQ:Host"] = RabbitMqHost,
                        ["RabbitMQ:Port"] = RabbitMqPort.ToString(),
                        ["RabbitMQ:Username"] = "guest",
                        ["RabbitMQ:Password"] = "guest"
                    });
                });
            });
    }

    private WebApplicationFactory<NonConformanceService.Api.Program> CreateNonConformanceServiceFactory()
    {
        return new WebApplicationFactory<NonConformanceService.Api.Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Database"] = PostgresConnectionString,
                        ["RabbitMQ:Host"] = RabbitMqHost,
                        ["RabbitMQ:Port"] = RabbitMqPort.ToString(),
                        ["RabbitMQ:Username"] = "guest",
                        ["RabbitMQ:Password"] = "guest"
                    });
                });
            });
    }

    private async Task InitializeServices()
    {
        // Create clients to trigger initialization
        _ = ProductServiceClient;
        _ = EquipmentServiceClient;
        _ = InspectionServiceClient;
        _ = NonConformanceServiceClient;

        // Apply migrations for each service
        using var productScope = ProductServiceProvider.CreateScope();
        using var equipmentScope = EquipmentServiceProvider.CreateScope();
        using var inspectionScope = InspectionServiceProvider.CreateScope();
        using var ncrScope = NonConformanceServiceProvider.CreateScope();

        var productDb = productScope.ServiceProvider.GetRequiredService<ProductDbContext>();
        var equipmentDb = equipmentScope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
        var inspectionDb = inspectionScope.ServiceProvider.GetRequiredService<InspectionDbContext>();
        var ncrDb = ncrScope.ServiceProvider.GetRequiredService<NcrDbContext>();

        await Task.WhenAll(
            productDb.Database.MigrateAsync(),
            equipmentDb.Database.MigrateAsync(),
            inspectionDb.Database.MigrateAsync(),
            ncrDb.Database.MigrateAsync()
        );

        // Allow time for MassTransit consumers to start
        await Task.Delay(2000);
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
    /// </summary>
    public static async Task WaitForEventPropagation(int milliseconds = 1000)
    {
        await Task.Delay(milliseconds);
    }

    /// <summary>
    /// Polls a condition until it returns true or timeout is reached.
    /// </summary>
    public static async Task<bool> WaitForCondition(
        Func<Task<bool>> condition,
        TimeSpan? timeout = null,
        TimeSpan? pollingInterval = null)
    {
        var timeoutValue = timeout ?? TimeSpan.FromSeconds(15);
        var intervalValue = pollingInterval ?? TimeSpan.FromMilliseconds(250);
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

[CollectionDefinition("E2E Tests")]
public class E2ETestCollection : ICollectionFixture<E2ETestFixture>
{
}

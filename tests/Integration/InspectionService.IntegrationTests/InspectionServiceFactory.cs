using InspectionService.Api.Infrastructure;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tests.Shared.Fixtures;
using Xunit;

namespace InspectionService.IntegrationTests;

public class InspectionServiceFactory : WebApplicationFactory<InspectionService.Api.Program>, IAsyncLifetime
{
    private readonly PostgresContainerFixture _postgres = new();

    public ITestHarness TestHarness { get; private set; } = null!;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            // Remove existing DbContext registration
            var dbContextDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<InspectionDbContext>));
            if (dbContextDescriptor != null)
            {
                services.Remove(dbContextDescriptor);
            }

            // Add test database
            services.AddDbContext<InspectionDbContext>(options =>
            {
                options.UseNpgsql(_postgres.ConnectionString);
            });

            // Replace MassTransit with test harness
            services.AddMassTransitTestHarness(cfg =>
            {
                cfg.AddConsumers(typeof(InspectionService.Api.Program).Assembly);
            });
        });
    }

    public async Task InitializeAsync()
    {
        await _postgres.InitializeAsync();

        // Create client to trigger service initialization
        _ = CreateClient();

        // Get test harness
        TestHarness = Services.GetRequiredService<ITestHarness>();
        await TestHarness.Start();

        // Create database schema
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }

    public new async Task DisposeAsync()
    {
        await TestHarness.Stop();
        await _postgres.DisposeAsync();
        await base.DisposeAsync();
    }
}

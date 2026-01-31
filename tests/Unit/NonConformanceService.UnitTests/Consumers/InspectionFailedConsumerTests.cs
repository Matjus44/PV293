using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NonConformanceService.Api.Features.Consumers;
using NonConformanceService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;
using Tests.Shared.Builders;
using Xunit;

namespace NonConformanceService.UnitTests.Consumers;

public class InspectionFailedConsumerTests : IAsyncDisposable
{
    private readonly ITestHarness _harness;
    private readonly NcrDbContext _dbContext;
    private readonly IServiceScope _scope;

    public InspectionFailedConsumerTests()
    {
        var services = new ServiceCollection();

        // Configure in-memory database with shared name
        var databaseName = $"NcrTestDb_{Guid.NewGuid()}";
        services.AddDbContext<NcrDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));

        services.AddMassTransitTestHarness(cfg =>
        {
            cfg.AddConsumer<InspectionFailedConsumer>();
        });

        var provider = services.BuildServiceProvider(true);
        _harness = provider.GetRequiredService<ITestHarness>();
        _scope = provider.CreateScope();
        _dbContext = _scope.ServiceProvider.GetRequiredService<NcrDbContext>();
    }

    public async ValueTask DisposeAsync()
    {
        await _harness.Stop();
        await _dbContext.DisposeAsync();
        _scope.Dispose();
    }

    [Fact]
    public async Task Consume_ShouldCreateNcrFromFailedInspection()
    {
        // Arrange
        await _harness.Start();

        var inspectionId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var message = TestDataBuilders.InspectionFailed()
            .WithInspectionId(inspectionId)
            .WithProductId(productId)
            .WithFailedMeasurementCount(1)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<InspectionFailed>();

        // Assert
        var ncr = await _dbContext.NonConformanceReports
            .FirstOrDefaultAsync(n => n.InspectionId == inspectionId);

        ncr.Should().NotBeNull();
        ncr!.ProductId.Should().Be(productId);
        ncr.Status.Should().Be(NcrStatus.Open);
        ncr.Notes.Should().Contain("Auto-created from failed inspection");
    }

    [Fact]
    public async Task Consume_WithManyFailures_ShouldSuggestScrap()
    {
        // Arrange
        await _harness.Start();

        var message = TestDataBuilders.InspectionFailed()
            .WithFailedMeasurementCount(3) // Many failures
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<InspectionFailed>();

        // Assert
        var ncr = await _dbContext.NonConformanceReports.FirstAsync();
        ncr.Notes.Should().Contain("SuggestedDisposition: Scrap");
    }

    [Fact]
    public async Task Consume_WithModerateFailures_ShouldSuggestRework()
    {
        // Arrange
        await _harness.Start();

        var message = TestDataBuilders.InspectionFailed()
            .WithFailedMeasurementCount(2) // Moderate failures
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<InspectionFailed>();

        // Assert
        var ncr = await _dbContext.NonConformanceReports.FirstAsync();
        ncr.Notes.Should().Contain("SuggestedDisposition: Rework");
    }

    [Fact]
    public async Task Consume_WithMinorFailure_ShouldSuggestUseAsIs()
    {
        // Arrange
        await _harness.Start();

        var message = TestDataBuilders.InspectionFailed()
            .WithFailedMeasurementCount(1) // Minor failure
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<InspectionFailed>();

        // Assert
        var ncr = await _dbContext.NonConformanceReports.FirstAsync();
        ncr.Notes.Should().Contain("SuggestedDisposition: UseAsIs");
    }

    [Fact]
    public async Task Consume_ShouldPublishNcrCreatedEvent()
    {
        // Arrange
        await _harness.Start();

        var inspectionId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var message = TestDataBuilders.InspectionFailed()
            .WithInspectionId(inspectionId)
            .WithProductId(productId)
            .WithFailedMeasurementCount(1)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<InspectionFailed>();

        // Assert
        var published = await _harness.Published.Any<NcrCreated>();
        published.Should().BeTrue();

        var ncrCreatedEvent = (await _harness.Published.SelectAsync<NcrCreated>().First()).Context.Message;
        ncrCreatedEvent.InspectionId.Should().Be(inspectionId);
        ncrCreatedEvent.ProductId.Should().Be(productId);
    }
}

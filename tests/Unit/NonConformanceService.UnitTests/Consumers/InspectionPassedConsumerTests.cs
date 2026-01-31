using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NonConformanceService.Api.Domain.Entities;
using NonConformanceService.Api.Features.Consumers;
using NonConformanceService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;
using Tests.Shared.Builders;
using Xunit;

namespace NonConformanceService.UnitTests.Consumers;

public class InspectionPassedConsumerTests : IAsyncDisposable
{
    private readonly ITestHarness _harness;
    private readonly NcrDbContext _dbContext;
    private readonly IServiceScope _scope;

    public InspectionPassedConsumerTests()
    {
        var services = new ServiceCollection();

        // Configure in-memory database with shared name
        var databaseName = $"NcrTestDb_{Guid.NewGuid()}";
        services.AddDbContext<NcrDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));

        services.AddMassTransitTestHarness(cfg =>
        {
            cfg.AddConsumer<InspectionPassedConsumer>();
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
    public async Task Consume_ShouldCloseNcr_WhenVerificationRequiredAndReInspectionMatches()
    {
        // Arrange
        await _harness.Start();

        var inspectionId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var ncr = new NonConformanceReport
        {
            Id = Guid.NewGuid(),
            InspectionId = Guid.NewGuid(), // Original inspection
            ProductId = productId,
            Status = NcrStatus.VerificationRequired,
            ReInspectionId = inspectionId, // Explicitly linked to this inspection
            Disposition = Disposition.Rework,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };
        _dbContext.NonConformanceReports.Add(ncr);
        await _dbContext.SaveChangesAsync();

        var message = TestDataBuilders.InspectionPassed()
            .WithInspectionId(inspectionId)
            .WithProductId(productId)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<InspectionPassed>();

        // Assert
        await _dbContext.Entry(ncr).ReloadAsync();
        ncr.Status.Should().Be(NcrStatus.Closed);
        ncr.ClosedAt.Should().NotBeNull();
        ncr.ClosedBy.Should().Be("inspection-service");
    }

    [Fact]
    public async Task Consume_ShouldCloseNcr_WhenVerificationRequiredAndProductMatches_NoReInspectionId()
    {
        // Arrange
        await _harness.Start();

        var productId = Guid.NewGuid();

        var ncr = new NonConformanceReport
        {
            Id = Guid.NewGuid(),
            InspectionId = Guid.NewGuid(),
            ProductId = productId,
            Status = NcrStatus.VerificationRequired,
            ReInspectionId = null, // No explicit link
            Disposition = Disposition.Rework,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };
        _dbContext.NonConformanceReports.Add(ncr);
        await _dbContext.SaveChangesAsync();

        var message = TestDataBuilders.InspectionPassed()
            .WithInspectionId(Guid.NewGuid()) // Different inspection
            .WithProductId(productId)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<InspectionPassed>();

        // Assert
        await _dbContext.Entry(ncr).ReloadAsync();
        ncr.Status.Should().Be(NcrStatus.Closed);
    }

    [Fact]
    public async Task Consume_ShouldNotCloseNcr_WhenDispositionIsNull()
    {
        // Arrange
        await _harness.Start();

        var inspectionId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var ncr = new NonConformanceReport
        {
            Id = Guid.NewGuid(),
            InspectionId = Guid.NewGuid(),
            ProductId = productId,
            Status = NcrStatus.VerificationRequired,
            ReInspectionId = inspectionId,
            Disposition = null, // Missing disposition
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };
        _dbContext.NonConformanceReports.Add(ncr);
        await _dbContext.SaveChangesAsync();

        var message = TestDataBuilders.InspectionPassed()
            .WithInspectionId(inspectionId)
            .WithProductId(productId)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<InspectionPassed>();

        // Assert
        await _dbContext.Entry(ncr).ReloadAsync();
        ncr.Status.Should().Be(NcrStatus.VerificationRequired); // Not changed
        ncr.ClosedAt.Should().BeNull();
    }

    [Fact]
    public async Task Consume_ShouldNotCloseNcr_WhenStatusIsNotVerificationRequired()
    {
        // Arrange
        await _harness.Start();

        var productId = Guid.NewGuid();

        var ncr = new NonConformanceReport
        {
            Id = Guid.NewGuid(),
            InspectionId = Guid.NewGuid(),
            ProductId = productId,
            Status = NcrStatus.Open, // Wrong status
            Disposition = Disposition.Rework,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };
        _dbContext.NonConformanceReports.Add(ncr);
        await _dbContext.SaveChangesAsync();

        var message = TestDataBuilders.InspectionPassed()
            .WithProductId(productId)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<InspectionPassed>();

        // Assert
        await _dbContext.Entry(ncr).ReloadAsync();
        ncr.Status.Should().Be(NcrStatus.Open); // Not changed
    }

    [Fact]
    public async Task Consume_ShouldPublishNcrClosedEvent()
    {
        // Arrange
        await _harness.Start();

        var inspectionId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var ncrId = Guid.NewGuid();

        var ncr = new NonConformanceReport
        {
            Id = ncrId,
            InspectionId = Guid.NewGuid(),
            ProductId = productId,
            Status = NcrStatus.VerificationRequired,
            ReInspectionId = inspectionId,
            Disposition = Disposition.Rework,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };
        _dbContext.NonConformanceReports.Add(ncr);
        await _dbContext.SaveChangesAsync();

        var message = TestDataBuilders.InspectionPassed()
            .WithInspectionId(inspectionId)
            .WithProductId(productId)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<InspectionPassed>();

        // Assert
        var published = await _harness.Published.Any<NcrClosed>();
        published.Should().BeTrue();

        var ncrClosedEvent = (await _harness.Published.SelectAsync<NcrClosed>().First()).Context.Message;
        ncrClosedEvent.NcrId.Should().Be(ncrId);
        ncrClosedEvent.Disposition.Should().Be(Disposition.Rework);
        ncrClosedEvent.ClosedBy.Should().Be("inspection-service");
    }

    [Fact]
    public async Task Consume_ShouldCloseMultipleNcrs_WhenMatchingCriteria()
    {
        // Arrange
        await _harness.Start();

        var productId = Guid.NewGuid();

        var ncr1 = new NonConformanceReport
        {
            Id = Guid.NewGuid(),
            InspectionId = Guid.NewGuid(),
            ProductId = productId,
            Status = NcrStatus.VerificationRequired,
            ReInspectionId = null, // No explicit link
            Disposition = Disposition.Rework,
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            UpdatedAt = DateTime.UtcNow.AddDays(-2)
        };
        var ncr2 = new NonConformanceReport
        {
            Id = Guid.NewGuid(),
            InspectionId = Guid.NewGuid(),
            ProductId = productId,
            Status = NcrStatus.VerificationRequired,
            ReInspectionId = null,
            Disposition = Disposition.UseAsIs,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };

        _dbContext.NonConformanceReports.AddRange(ncr1, ncr2);
        await _dbContext.SaveChangesAsync();

        var message = TestDataBuilders.InspectionPassed()
            .WithProductId(productId)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<InspectionPassed>();

        // Assert - use AsNoTracking to get fresh data and filter by specific product
        var closedNcrs = await _dbContext.NonConformanceReports
            .AsNoTracking()
            .Where(n => n.ProductId == productId && n.Status == NcrStatus.Closed)
            .ToListAsync();

        closedNcrs.Should().HaveCount(2);
    }
}

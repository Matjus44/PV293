using EquipmentService.Api.Domain.Entities;
using EquipmentService.Api.Features.Consumers;
using EquipmentService.Api.Infrastructure;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;
using Tests.Shared.Builders;
using Xunit;

namespace EquipmentService.UnitTests.Policies;

public class EquipmentAvailabilityPolicyTests : IAsyncDisposable
{
    private readonly ITestHarness _harness;
    private readonly EquipmentDbContext _dbContext;
    private readonly IServiceScope _scope;

    public EquipmentAvailabilityPolicyTests()
    {
        var services = new ServiceCollection();

        // Configure in-memory database with shared name
        var databaseName = $"EquipmentTestDb_{Guid.NewGuid()}";
        services.AddDbContext<EquipmentDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));

        services.AddSingleton(Substitute.For<ILogger<EquipmentAvailabilityPolicy>>());

        services.AddMassTransitTestHarness(cfg =>
        {
            cfg.AddConsumer<EquipmentAvailabilityPolicy>();
        });

        var provider = services.BuildServiceProvider(true);
        _harness = provider.GetRequiredService<ITestHarness>();
        _scope = provider.CreateScope();
        _dbContext = _scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
    }

    public async ValueTask DisposeAsync()
    {
        await _harness.Stop();
        await _dbContext.DisposeAsync();
        _scope.Dispose();
    }

    private async Task<Equipment> SeedEquipment(EquipmentStatus status = EquipmentStatus.Operational)
    {
        var equipment = new Equipment
        {
            Id = Guid.NewGuid(),
            Identifier = "EQ-TEST-001",
            Name = "Test Equipment",
            Type = EquipmentType.Sensor,
            Status = status,
            CalibrationValidUntil = DateTime.UtcNow.AddMonths(6)
        };
        _dbContext.Equipment.Add(equipment);
        await _dbContext.SaveChangesAsync();
        return equipment;
    }

    [Fact]
    public async Task Consume_EquipmentRegistered_ShouldPublishStatusChanged()
    {
        // Arrange
        await _harness.Start();
        var equipment = await SeedEquipment();

        var message = TestDataBuilders.EquipmentRegistered()
            .WithEquipmentId(equipment.Id)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<EquipmentRegistered>(x => x.Context.Message.EquipmentId == equipment.Id);

        // Assert - filter by specific equipment for test isolation
        var published = await _harness.Published.Any<EquipmentStatusChanged>(
            x => x.Context.Message.EquipmentId == equipment.Id);
        published.Should().BeTrue();

        var statusChanged = (await _harness.Published.SelectAsync<EquipmentStatusChanged>(
            x => x.Context.Message.EquipmentId == equipment.Id).First()).Context.Message;
        statusChanged.EquipmentId.Should().Be(equipment.Id);
        statusChanged.Status.Should().Be(equipment.Status);
    }

    [Fact]
    public async Task Consume_CalibrationRecorded_ShouldPublishStatusChanged()
    {
        // Arrange
        await _harness.Start();
        var equipment = await SeedEquipment();

        var message = new CalibrationRecorded
        {
            EquipmentId = equipment.Id,
            CalibrationRecordId = Guid.NewGuid(),
            CalibratedAt = DateTime.UtcNow,
            CalibratedBy = "Technician",
            ValidUntil = DateTime.UtcNow.AddYears(1)
        };

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<CalibrationRecorded>(x => x.Context.Message.EquipmentId == equipment.Id);

        // Assert - filter by specific equipment for test isolation
        var published = await _harness.Published.Any<EquipmentStatusChanged>(
            x => x.Context.Message.EquipmentId == equipment.Id);
        published.Should().BeTrue();
    }

    [Fact]
    public async Task Consume_MaintenanceStarted_ShouldPublishStatusChanged()
    {
        // Arrange
        await _harness.Start();
        var equipment = await SeedEquipment();

        var message = new MaintenanceStarted
        {
            EquipmentId = equipment.Id,
            MaintenanceEventId = Guid.NewGuid(),
            MaintenanceType = MaintenanceType.Scheduled,
            PerformedBy = "Technician"
        };

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<MaintenanceStarted>(x => x.Context.Message.EquipmentId == equipment.Id);

        // Assert - filter by specific equipment for test isolation
        var published = await _harness.Published.Any<EquipmentStatusChanged>(
            x => x.Context.Message.EquipmentId == equipment.Id);
        published.Should().BeTrue();
    }

    [Fact]
    public async Task Consume_EquipmentFlagged_ShouldPublishStatusChanged()
    {
        // Arrange
        await _harness.Start();
        var equipment = await SeedEquipment(EquipmentStatus.Flagged);

        var message = new EquipmentFlagged
        {
            EquipmentId = equipment.Id,
            Reason = "Multiple failures",
            ConsecutiveFailureCount = 5
        };

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<EquipmentFlagged>(x => x.Context.Message.EquipmentId == equipment.Id);

        // Assert - filter by specific equipment for test isolation
        var published = await _harness.Published.Any<EquipmentStatusChanged>(
            x => x.Context.Message.EquipmentId == equipment.Id);
        published.Should().BeTrue();

        var statusChanged = (await _harness.Published.SelectAsync<EquipmentStatusChanged>(
            x => x.Context.Message.EquipmentId == equipment.Id).First()).Context.Message;
        statusChanged.Status.Should().Be(EquipmentStatus.Flagged);
    }

    [Fact]
    public async Task Consume_UnknownEquipment_ShouldNotPublishStatusChanged()
    {
        // Arrange
        await _harness.Start();

        var unknownEquipmentId = Guid.NewGuid();
        var message = TestDataBuilders.EquipmentRegistered()
            .WithEquipmentId(unknownEquipmentId) // Unknown equipment
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<EquipmentRegistered>(x => x.Context.Message.EquipmentId == unknownEquipmentId);

        // Assert - Give some time for any potential publish, then check for this specific equipment
        await Task.Delay(100);
        var published = await _harness.Published.Any<EquipmentStatusChanged>(
            x => x.Context.Message.EquipmentId == unknownEquipmentId);
        published.Should().BeFalse();
    }
}

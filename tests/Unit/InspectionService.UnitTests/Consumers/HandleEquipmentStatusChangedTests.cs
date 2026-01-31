using FluentAssertions;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Features.Consumers;
using InspectionService.Api.Infrastructure;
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

namespace InspectionService.UnitTests.Consumers;

public class HandleEquipmentStatusChangedTests : IAsyncDisposable
{
    private readonly ITestHarness _harness;
    private readonly InspectionDbContext _dbContext;
    private readonly IServiceScope _scope;

    public HandleEquipmentStatusChangedTests()
    {
        var services = new ServiceCollection();

        // Configure in-memory database with shared name
        var databaseName = $"InspectionTestDb_{Guid.NewGuid()}";
        services.AddDbContext<InspectionDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));

        services.AddSingleton(Substitute.For<ILogger<HandleEquipmentStatusChanged>>());

        services.AddMassTransitTestHarness(cfg =>
        {
            cfg.AddConsumer<HandleEquipmentStatusChanged>();
        });

        var provider = services.BuildServiceProvider(true);
        _harness = provider.GetRequiredService<ITestHarness>();
        _scope = provider.CreateScope();
        _dbContext = _scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
    }

    public async ValueTask DisposeAsync()
    {
        await _harness.Stop();
        await _dbContext.DisposeAsync();
        _scope.Dispose();
    }

    [Fact]
    public async Task Consume_ShouldCacheEquipmentStatus_WhenEquipmentNotExists()
    {
        // Arrange
        await _harness.Start();

        var equipmentId = Guid.NewGuid();
        var message = TestDataBuilders.EquipmentStatusChanged()
            .WithEquipmentId(equipmentId)
            .WithIdentifier("EQ-TEST-001")
            .WithStatus(EquipmentStatus.Operational)
            .WithCalibrationValidUntil(DateTime.UtcNow.AddMonths(6))
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<EquipmentStatusChanged>(x => x.Context.Message.EquipmentId == equipmentId);

        // Assert - use AsNoTracking to get fresh data
        var cached = await _dbContext.CachedEquipmentStatuses
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EquipmentId == equipmentId);

        cached.Should().NotBeNull();
        cached!.Identifier.Should().Be("EQ-TEST-001");
        cached.Status.Should().Be(EquipmentStatus.Operational);
        cached.CalibrationValidUntil.Should().NotBeNull();
    }

    [Fact]
    public async Task Consume_ShouldUpdateExistingEquipmentStatus()
    {
        // Arrange
        await _harness.Start();

        var equipmentId = Guid.NewGuid();

        // Add existing cache entry
        var existing = new CachedEquipmentStatus
        {
            EquipmentId = equipmentId,
            Identifier = "EQ-OLD-001",
            Status = EquipmentStatus.Offline,
            CalibrationValidUntil = null,
            SyncedAt = DateTime.UtcNow.AddDays(-1)
        };
        _dbContext.CachedEquipmentStatuses.Add(existing);
        await _dbContext.SaveChangesAsync();

        var message = TestDataBuilders.EquipmentStatusChanged()
            .WithEquipmentId(equipmentId)
            .WithIdentifier("EQ-NEW-001")
            .WithStatus(EquipmentStatus.Operational)
            .WithCalibrationValidUntil(DateTime.UtcNow.AddMonths(12))
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<EquipmentStatusChanged>(x => x.Context.Message.EquipmentId == equipmentId);

        // Assert - use AsNoTracking to get fresh data from the database
        var cached = await _dbContext.CachedEquipmentStatuses
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EquipmentId == equipmentId);

        cached.Should().NotBeNull();
        cached!.Identifier.Should().Be("EQ-NEW-001");
        cached.Status.Should().Be(EquipmentStatus.Operational);
        cached.CalibrationValidUntil.Should().NotBeNull();
    }

    [Theory]
    [InlineData(EquipmentStatus.Operational)]
    [InlineData(EquipmentStatus.Offline)]
    [InlineData(EquipmentStatus.Maintenance)]
    [InlineData(EquipmentStatus.Flagged)]
    public async Task Consume_ShouldCacheAllEquipmentStatuses(EquipmentStatus status)
    {
        // Arrange
        await _harness.Start();

        var equipmentId = Guid.NewGuid();
        var message = TestDataBuilders.EquipmentStatusChanged()
            .WithEquipmentId(equipmentId)
            .WithStatus(status)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<EquipmentStatusChanged>(x => x.Context.Message.EquipmentId == equipmentId);

        // Assert - use AsNoTracking to get fresh data
        var cached = await _dbContext.CachedEquipmentStatuses
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EquipmentId == equipmentId);

        cached.Should().NotBeNull();
        cached!.Status.Should().Be(status);
    }
}

using System.Net.Http.Json;
using FluentAssertions;
using InspectionService.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts.Enums;
using Xunit;

namespace QualityControlSystem.E2ETests.Flows;

/// <summary>
/// Tests the Equipment Status Caching flow:
/// EquipmentService → EquipmentRegistered/StatusChanged → InspectionService (caches status)
/// </summary>
[Collection("E2E Tests")]
public class EquipmentStatusCachingFlowTests
{
    private readonly E2ETestFixture _fixture;

    public EquipmentStatusCachingFlowTests(E2ETestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task WhenEquipmentRegistered_ThenInspectionServiceCachesStatus()
    {
        // Arrange & Act - Register new equipment
        var equipmentRequest = new
        {
            Identifier = $"E2E-EQ-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "E2E Test Equipment",
            Type = EquipmentType.Sensor,
            Location = "E2E Lab"
        };

        var equipmentResponse = await _fixture.EquipmentServiceClient.PostAsJsonAsync("/api/equipment", equipmentRequest);
        equipmentResponse.EnsureSuccessStatusCode();
        var equipment = await equipmentResponse.Content.ReadFromJsonAsync<EquipmentResponse>();
        equipment.Should().NotBeNull();

        // Assert - Wait for event propagation and verify InspectionService cached the status
        var statusCached = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();

            var cachedStatus = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment!.Id);

            return cachedStatus != null;
        });

        statusCached.Should().BeTrue("Equipment status should be cached in InspectionService");

        // Verify the cached status details
        using var verifyScope = _fixture.InspectionServiceProvider.CreateScope();
        var verifyDbContext = verifyScope.ServiceProvider.GetRequiredService<InspectionDbContext>();
        var cachedStatus = await verifyDbContext.CachedEquipmentStatuses
            .FirstOrDefaultAsync(s => s.EquipmentId == equipment!.Id);

        cachedStatus.Should().NotBeNull();
        cachedStatus!.Identifier.Should().Be(equipmentRequest.Identifier);
        cachedStatus.Status.Should().Be(EquipmentStatus.Operational);
    }

    [Fact]
    public async Task WhenCalibrationRecorded_ThenInspectionServiceUpdatesCache()
    {
        // Arrange - Register equipment first
        var equipmentRequest = new
        {
            Identifier = $"E2E-CAL-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "E2E Calibration Test Equipment",
            Type = EquipmentType.CNC,
            Location = "E2E Lab"
        };

        var equipmentResponse = await _fixture.EquipmentServiceClient.PostAsJsonAsync("/api/equipment", equipmentRequest);
        equipmentResponse.EnsureSuccessStatusCode();
        var equipment = await equipmentResponse.Content.ReadFromJsonAsync<EquipmentResponse>();

        // Wait for initial status to be cached
        await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cached = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment!.Id);
            return cached != null;
        });

        // Act - Record calibration
        var calibrationValidUntil = DateTime.UtcNow.AddYears(1);
        var calibrationRequest = new
        {
            CalibratedBy = "E2E Test Technician",
            ValidUntil = calibrationValidUntil,
            CertificateReference = "E2E-CERT-001"
        };

        var calibrationResponse = await _fixture.EquipmentServiceClient.PostAsJsonAsync(
            $"/api/equipment/{equipment!.Id}/calibration", calibrationRequest);
        calibrationResponse.EnsureSuccessStatusCode();

        // Assert - Wait for updated status to be cached with calibration info
        var calibrationCached = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();

            var cachedStatus = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);

            return cachedStatus?.CalibrationValidUntil != null;
        });

        calibrationCached.Should().BeTrue("Calibration status should be cached in InspectionService");
    }

    private record EquipmentResponse(Guid Id);
}

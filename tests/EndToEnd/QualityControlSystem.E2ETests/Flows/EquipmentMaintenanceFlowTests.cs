using System.Net.Http.Json;
using FluentAssertions;
using EquipmentService.Api.Infrastructure;
using InspectionService.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts.Enums;
using Xunit;

namespace QualityControlSystem.E2ETests.Flows;

/// <summary>
/// Tests the Equipment Maintenance lifecycle flow:
/// EquipmentService (start/complete maintenance) → InspectionService (cache status updates)
/// </summary>
[Collection("E2E Tests")]
public class EquipmentMaintenanceFlowTests
{
    private readonly E2ETestFixture _fixture;

    public EquipmentMaintenanceFlowTests(E2ETestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task MaintenanceLifecycle_StartToComplete_UpdatesStatusAcrossServices()
    {
        // Arrange - Register operational equipment
        var equipmentRequest = new
        {
            Identifier = $"E2E-MLC-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "E2E Maintenance Lifecycle Equipment",
            Type = EquipmentType.Sensor,
            Location = "E2E Lab"
        };

        var equipmentResponse = await _fixture.EquipmentServiceClient.PostAsJsonAsync("/api/equipment", equipmentRequest);
        equipmentResponse.EnsureSuccessStatusCode();
        var equipment = await equipmentResponse.Content.ReadFromJsonAsync<EquipmentResponse>();
        equipment.Should().NotBeNull();

        // Record calibration
        var calibrationRequest = new
        {
            CalibratedBy = "E2E Technician",
            ValidUntil = DateTime.UtcNow.AddYears(1),
            CertificateReference = "E2E-CERT-MLC-001"
        };
        await _fixture.EquipmentServiceClient.PostAsJsonAsync(
            $"/api/equipment/{equipment!.Id}/calibration", calibrationRequest);

        // Wait for equipment to be cached in InspectionService
        await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cached = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);
            return cached != null && cached.Status == EquipmentStatus.Operational;
        });

        // Verify initial status is Operational in both services
        using (var scope = _fixture.EquipmentServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
            var eq = await dbContext.Equipment.FirstOrDefaultAsync(e => e.Id == equipment.Id);
            eq.Should().NotBeNull();
            eq!.Status.Should().Be(EquipmentStatus.Operational);
        }

        // Act Step 1 - Start maintenance
        var maintenanceRequest = new
        {
            Type = MaintenanceType.Corrective,
            PerformedBy = "E2E Technician",
            Description = "Corrective maintenance for lifecycle test",
            Notes = "Testing maintenance lifecycle"
        };

        var startMaintenanceResponse = await _fixture.EquipmentServiceClient.PostAsJsonAsync(
            $"/api/equipment/{equipment.Id}/maintenance/start", maintenanceRequest);
        startMaintenanceResponse.EnsureSuccessStatusCode();

        // Assert Step 1 - Verify status is Maintenance in both services
        var maintenanceStarted = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.EquipmentServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
            var eq = await dbContext.Equipment.FirstOrDefaultAsync(e => e.Id == equipment.Id);
            return eq?.Status == EquipmentStatus.Maintenance;
        });
        maintenanceStarted.Should().BeTrue("Equipment should be in Maintenance status in EquipmentService");

        var cacheUpdatedToMaintenance = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cached = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);
            return cached?.Status == EquipmentStatus.Maintenance;
        });
        cacheUpdatedToMaintenance.Should().BeTrue("InspectionService cache should reflect Maintenance status");

        // Act Step 2 - Complete maintenance
        var completeRequest = new
        {
            Notes = "Maintenance completed successfully",
            MarkAsOperational = true
        };

        var completeMaintenanceResponse = await _fixture.EquipmentServiceClient.PostAsJsonAsync(
            $"/api/equipment/{equipment.Id}/maintenance/complete", completeRequest);
        completeMaintenanceResponse.EnsureSuccessStatusCode();

        // Assert Step 2 - Verify status is back to Operational in both services
        var maintenanceCompleted = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.EquipmentServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
            var eq = await dbContext.Equipment.FirstOrDefaultAsync(e => e.Id == equipment.Id);
            return eq?.Status == EquipmentStatus.Operational;
        });
        maintenanceCompleted.Should().BeTrue("Equipment should be back to Operational status in EquipmentService");

        var cacheUpdatedToOperational = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cached = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);
            return cached?.Status == EquipmentStatus.Operational;
        });
        cacheUpdatedToOperational.Should().BeTrue("InspectionService cache should reflect Operational status after maintenance");
    }

    private record EquipmentResponse(Guid Id);
}

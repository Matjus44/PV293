using System.Net.Http.Json;
using FluentAssertions;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts.Enums;
using Xunit;

namespace QualityControlSystem.E2ETests.Flows;

/// <summary>
/// Tests inspection rejection flows when equipment validation fails:
/// - Equipment under maintenance
/// - Equipment with expired calibration
/// - Equipment not found in cache
/// </summary>
[Collection("E2E Tests")]
public class InspectionRejectionFlowTests
{
    private readonly E2ETestFixture _fixture;

    public InspectionRejectionFlowTests(E2ETestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task WhenEquipmentUnderMaintenance_ThenInspectionIsRejected()
    {
        // Arrange - Register equipment and start maintenance
        var equipmentRequest = new
        {
            Identifier = $"E2E-MNT-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "E2E Maintenance Test Equipment",
            Type = EquipmentType.CNC,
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
            CertificateReference = "E2E-CERT-MNT-001"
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
            return cached?.CalibrationValidUntil != null;
        });

        // Start maintenance
        var maintenanceRequest = new
        {
            Type = MaintenanceType.Scheduled,
            PerformedBy = "E2E Technician",
            Description = "Scheduled maintenance for testing",
            Notes = (string?)null
        };

        var maintenanceResponse = await _fixture.EquipmentServiceClient.PostAsJsonAsync(
            $"/api/equipment/{equipment.Id}/maintenance/start", maintenanceRequest);
        maintenanceResponse.EnsureSuccessStatusCode();

        // Wait for maintenance status to be cached in InspectionService
        var maintenanceCached = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();

            var cachedStatus = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);

            return cachedStatus?.Status == EquipmentStatus.Maintenance;
        });

        maintenanceCached.Should().BeTrue("Maintenance status should be cached");

        // Setup a quality rule
        var productId = Guid.NewGuid();
        var parameterId = Guid.NewGuid();

        using (var scope = _fixture.InspectionServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            dbContext.CachedQualityRules.Add(new CachedQualityRule
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                ParameterId = parameterId,
                ParameterName = "Temperature",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Range,
                MinValue = 0m,
                MaxValue = 100m,
                SyncedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        // Act - Try to submit CNC inspection with equipment under maintenance
        var inspectionRequest = new
        {
            ProductId = productId,
            EquipmentId = equipment.Id,
            SourceType = SourceType.CNC,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "Temperature", MeasuredValue = "50" }
            }
        };

        var inspectionResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", inspectionRequest);

        // Assert - Inspection should be rejected
        inspectionResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);

        var errorResponse = await inspectionResponse.Content.ReadFromJsonAsync<ErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Message.Should().Contain("not operational");
    }

    [Fact]
    public async Task WhenEquipmentCalibrationExpired_ThenInspectionIsRejected()
    {
        // Arrange - Seed equipment with expired calibration directly in InspectionService cache
        var equipmentId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var parameterId = Guid.NewGuid();

        using (var scope = _fixture.InspectionServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();

            // Seed equipment with expired calibration
            dbContext.CachedEquipmentStatuses.Add(new CachedEquipmentStatus
            {
                EquipmentId = equipmentId,
                Identifier = $"E2E-EXP-{Guid.NewGuid():N}".Substring(0, 20),
                Status = EquipmentStatus.Operational,
                CalibrationValidUntil = DateTime.UtcNow.AddDays(-1), // Expired yesterday
                SyncedAt = DateTime.UtcNow
            });

            // Seed quality rule
            dbContext.CachedQualityRules.Add(new CachedQualityRule
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                ParameterId = parameterId,
                ParameterName = "Pressure",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Range,
                MinValue = 0m,
                MaxValue = 100m,
                SyncedAt = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync();
        }

        // Act - Try to submit CNC inspection with expired calibration equipment
        var inspectionRequest = new
        {
            ProductId = productId,
            EquipmentId = equipmentId,
            SourceType = SourceType.CNC,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "Pressure", MeasuredValue = "50" }
            }
        };

        var inspectionResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", inspectionRequest);

        // Assert - Inspection should be rejected
        inspectionResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);

        var errorResponse = await inspectionResponse.Content.ReadFromJsonAsync<ErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Message.Should().Contain("expired calibration");
    }

    [Fact]
    public async Task WhenEquipmentNotInCache_ThenInspectionIsRejected()
    {
        // Arrange - Use an unknown equipment ID (not in cache)
        var unknownEquipmentId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var parameterId = Guid.NewGuid();

        // Seed quality rule
        using (var scope = _fixture.InspectionServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            dbContext.CachedQualityRules.Add(new CachedQualityRule
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                ParameterId = parameterId,
                ParameterName = "Weight",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Range,
                MinValue = 0m,
                MaxValue = 100m,
                SyncedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        // Act - Try to submit CNC inspection with unknown equipment
        var inspectionRequest = new
        {
            ProductId = productId,
            EquipmentId = unknownEquipmentId,
            SourceType = SourceType.CNC,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "Weight", MeasuredValue = "50" }
            }
        };

        var inspectionResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", inspectionRequest);

        // Assert - Inspection should be rejected
        inspectionResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);

        var errorResponse = await inspectionResponse.Content.ReadFromJsonAsync<ErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Message.Should().Contain("not found");
    }

    private record EquipmentResponse(Guid Id);
    private record ErrorResponse(string Message);
}

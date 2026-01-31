using System.Net.Http.Json;
using FluentAssertions;
using EquipmentService.Api.Infrastructure;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts.Enums;
using Xunit;

namespace QualityControlSystem.E2ETests.Flows;

/// <summary>
/// Tests the Equipment Flagging flow:
/// EquipmentService flags equipment after consecutive failures → InspectionService cache updates
/// </summary>
[Collection("E2E Tests")]
public class EquipmentFlaggingFlowTests
{
    private readonly E2ETestFixture _fixture;

    public EquipmentFlaggingFlowTests(E2ETestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task WhenEquipmentReceivesFiveConsecutiveFailures_ThenEquipmentIsFlagged()
    {
        // Arrange - Register new equipment
        var equipmentRequest = new
        {
            Identifier = $"E2E-FLAG-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "E2E Flagging Test Equipment",
            Type = EquipmentType.CNC,
            Location = "E2E Lab"
        };

        var equipmentResponse = await _fixture.EquipmentServiceClient.PostAsJsonAsync("/api/equipment", equipmentRequest);
        equipmentResponse.EnsureSuccessStatusCode();
        var equipment = await equipmentResponse.Content.ReadFromJsonAsync<EquipmentResponse>();
        equipment.Should().NotBeNull();

        // Record calibration so equipment is valid for inspection
        var calibrationRequest = new
        {
            CalibratedBy = "E2E Technician",
            ValidUntil = DateTime.UtcNow.AddYears(1),
            CertificateReference = "E2E-CERT-FLAG-001"
        };
        var calibrationResponse = await _fixture.EquipmentServiceClient.PostAsJsonAsync(
            $"/api/equipment/{equipment!.Id}/calibration", calibrationRequest);
        calibrationResponse.EnsureSuccessStatusCode();

        // Wait for equipment to be cached in InspectionService
        await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cached = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);
            return cached?.CalibrationValidUntil != null;
        });

        // Setup a quality rule that will cause failures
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
                MaxValue = 10m, // Very narrow range to ensure failure
                SyncedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        // Act - Submit 5 consecutive failing inspections
        for (int i = 0; i < 5; i++)
        {
            var inspectionRequest = new
            {
                ProductId = productId,
                EquipmentId = equipment.Id,
                SourceType = SourceType.CNC,
                Measurements = new[]
                {
                    new { ParameterId = parameterId, ParameterName = "Temperature", MeasuredValue = "999" } // Out of range
                }
            };

            var inspectionResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", inspectionRequest);
            inspectionResponse.EnsureSuccessStatusCode();

            // Wait a bit between inspections to ensure event processing
            await Task.Delay(200);
        }

        // Assert - Wait for equipment to be flagged
        var equipmentFlagged = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.EquipmentServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();

            var eq = await dbContext.Equipment.FirstOrDefaultAsync(e => e.Id == equipment.Id);
            return eq?.Status == EquipmentStatus.Flagged;
        });

        equipmentFlagged.Should().BeTrue("Equipment should be flagged after 5 consecutive failures");

        // Verify InspectionService cache is also updated
        var cacheUpdated = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();

            var cachedStatus = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);

            return cachedStatus?.Status == EquipmentStatus.Flagged;
        });

        cacheUpdated.Should().BeTrue("InspectionService cache should reflect flagged status");
    }

    [Fact]
    public async Task WhenFlaggedEquipment_ThenAutomatedInspectionIsRejected()
    {
        // Arrange - Register equipment and flag it
        var equipmentRequest = new
        {
            Identifier = $"E2E-REJ-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "E2E Rejection Test Equipment",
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
            CertificateReference = "E2E-CERT-REJ-001"
        };
        await _fixture.EquipmentServiceClient.PostAsJsonAsync(
            $"/api/equipment/{equipment!.Id}/calibration", calibrationRequest);

        // Wait for equipment to be cached
        await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cached = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);
            return cached?.CalibrationValidUntil != null;
        });

        // Directly flag the equipment in InspectionService cache
        using (var scope = _fixture.InspectionServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cachedEquipment = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);

            cachedEquipment!.Status = EquipmentStatus.Flagged;
            await dbContext.SaveChangesAsync();
        }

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

        // Act - Try to submit CNC inspection with flagged equipment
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

    private record EquipmentResponse(Guid Id);
    private record ErrorResponse(string Message);
}

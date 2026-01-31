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
/// Tests calibration expiry handling:
/// When equipment calibration expires, automated inspections should be rejected.
/// Note: The CalibrationExpiryCheckerService is removed in test environment,
/// so we test by seeding expired calibration directly.
/// </summary>
[Collection("E2E Tests")]
public class CalibrationExpiryFlowTests
{
    private readonly E2ETestFixture _fixture;

    public CalibrationExpiryFlowTests(E2ETestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task WhenCalibrationExpires_ThenAutomatedInspectionIsRejected()
    {
        // Arrange - Register equipment and record calibration that expires soon
        var equipmentRequest = new
        {
            Identifier = $"E2E-EXPIRY-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "E2E Calibration Expiry Test Equipment",
            Type = EquipmentType.CNC,
            Location = "E2E Lab"
        };

        var equipmentResponse = await _fixture.EquipmentServiceClient.PostAsJsonAsync("/api/equipment", equipmentRequest);
        equipmentResponse.EnsureSuccessStatusCode();
        var equipment = await equipmentResponse.Content.ReadFromJsonAsync<EquipmentResponse>();
        equipment.Should().NotBeNull();

        // Record valid calibration first
        var calibrationRequest = new
        {
            CalibratedBy = "E2E Technician",
            ValidUntil = DateTime.UtcNow.AddYears(1),
            CertificateReference = "E2E-CERT-EXPIRY-001"
        };
        await _fixture.EquipmentServiceClient.PostAsJsonAsync(
            $"/api/equipment/{equipment!.Id}/calibration", calibrationRequest);

        // Wait for equipment to be cached in InspectionService with valid calibration
        await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cached = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);
            return cached?.CalibrationValidUntil != null && cached.CalibrationValidUntil > DateTime.UtcNow;
        });

        // Now simulate calibration expiry by updating the cache directly
        // (In production, this would be handled by CalibrationExpiryCheckerService)
        using (var scope = _fixture.InspectionServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cachedEquipment = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);

            cachedEquipment!.CalibrationValidUntil = DateTime.UtcNow.AddDays(-1); // Expired yesterday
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

        // Act - Try to submit CNC inspection with expired calibration equipment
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

        // Assert - Inspection should be rejected due to expired calibration
        inspectionResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);

        var errorResponse = await inspectionResponse.Content.ReadFromJsonAsync<ErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Message.Should().Contain("expired calibration");
    }

    [Fact]
    public async Task WhenCalibrationValid_ThenAutomatedInspectionIsAccepted()
    {
        // Arrange - Register equipment with valid calibration
        var equipmentRequest = new
        {
            Identifier = $"E2E-VALID-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "E2E Valid Calibration Test Equipment",
            Type = EquipmentType.CNC,
            Location = "E2E Lab"
        };

        var equipmentResponse = await _fixture.EquipmentServiceClient.PostAsJsonAsync("/api/equipment", equipmentRequest);
        equipmentResponse.EnsureSuccessStatusCode();
        var equipment = await equipmentResponse.Content.ReadFromJsonAsync<EquipmentResponse>();
        equipment.Should().NotBeNull();

        // Record valid calibration
        var calibrationRequest = new
        {
            CalibratedBy = "E2E Technician",
            ValidUntil = DateTime.UtcNow.AddYears(1),
            CertificateReference = "E2E-CERT-VALID-001"
        };
        await _fixture.EquipmentServiceClient.PostAsJsonAsync(
            $"/api/equipment/{equipment!.Id}/calibration", calibrationRequest);

        // Wait for equipment to be cached in InspectionService with valid calibration
        await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cached = await dbContext.CachedEquipmentStatuses
                .FirstOrDefaultAsync(s => s.EquipmentId == equipment.Id);
            return cached?.CalibrationValidUntil != null && cached.CalibrationValidUntil > DateTime.UtcNow;
        });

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

        // Act - Submit CNC inspection with valid calibration equipment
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

        // Assert - Inspection should be accepted
        inspectionResponse.EnsureSuccessStatusCode();

        var result = await inspectionResponse.Content.ReadFromJsonAsync<InspectionResponse>();
        result.Should().NotBeNull();
        result!.Status.Should().Be(InspectionStatus.Passed);
    }

    private record EquipmentResponse(Guid Id);
    private record InspectionResponse(Guid InspectionId, InspectionStatus Status);
    private record ErrorResponse(string Message);
}

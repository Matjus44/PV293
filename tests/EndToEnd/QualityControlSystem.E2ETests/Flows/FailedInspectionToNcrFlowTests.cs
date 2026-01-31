using System.Net.Http.Json;
using FluentAssertions;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NonConformanceService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Xunit;

namespace QualityControlSystem.E2ETests.Flows;

/// <summary>
/// Tests the Failed Inspection → Auto NCR flow:
/// InspectionService → InspectionFailed → NonConformanceService (creates NCR)
/// </summary>
[Collection("E2E Tests")]
public class FailedInspectionToNcrFlowTests
{
    private readonly E2ETestFixture _fixture;

    public FailedInspectionToNcrFlowTests(E2ETestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task WhenInspectionFails_ThenNcrIsAutoCreated()
    {
        // Arrange - Setup a product with cached quality rule in InspectionService
        var productId = Guid.NewGuid();
        var parameterId = Guid.NewGuid();

        using (var scope = _fixture.InspectionServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();

            // Seed a quality rule that will cause the inspection to fail
            dbContext.CachedQualityRules.Add(new CachedQualityRule
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                ParameterId = parameterId,
                ParameterName = "Temperature",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Range,
                MinValue = 10m,
                MaxValue = 50m, // Narrow range to ensure failure
                SyncedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        // Act - Submit an inspection that will fail
        var inspectionRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "Temperature", MeasuredValue = "999" } // Way out of range
            }
        };

        var inspectionResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", inspectionRequest);
        inspectionResponse.EnsureSuccessStatusCode();
        var inspection = await inspectionResponse.Content.ReadFromJsonAsync<InspectionResponse>();
        inspection.Should().NotBeNull();

        // Assert - Wait for NCR to be auto-created in NonConformanceService
        var ncrCreated = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.NonConformanceServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();

            var ncr = await dbContext.NonConformanceReports
                .FirstOrDefaultAsync(n => n.InspectionId == inspection!.InspectionId);

            return ncr != null;
        });

        ncrCreated.Should().BeTrue("NCR should be auto-created when inspection fails");

        // Verify NCR details
        using var verifyScope = _fixture.NonConformanceServiceProvider.CreateScope();
        var verifyDbContext = verifyScope.ServiceProvider.GetRequiredService<NcrDbContext>();
        var createdNcr = await verifyDbContext.NonConformanceReports
            .FirstOrDefaultAsync(n => n.InspectionId == inspection!.InspectionId);

        createdNcr.Should().NotBeNull();
        createdNcr!.ProductId.Should().Be(productId);
        createdNcr.Status.Should().Be(NcrStatus.Open);
        createdNcr.Notes.Should().Contain("Auto-created from failed inspection");
    }

    [Fact]
    public async Task WhenInspectionFailsWithManyMeasurements_ThenNcrSuggestsScrap()
    {
        // Arrange - Setup multiple quality rules
        var productId = Guid.NewGuid();
        var param1Id = Guid.NewGuid();
        var param2Id = Guid.NewGuid();
        var param3Id = Guid.NewGuid();

        using (var scope = _fixture.InspectionServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();

            // Seed multiple rules that will fail
            dbContext.CachedQualityRules.AddRange(
                CreateCachedRule(productId, param1Id, "Param1", 0, 10),
                CreateCachedRule(productId, param2Id, "Param2", 0, 10),
                CreateCachedRule(productId, param3Id, "Param3", 0, 10)
            );
            await dbContext.SaveChangesAsync();
        }

        // Act - Submit an inspection with multiple failing measurements
        var inspectionRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = param1Id, ParameterName = "Param1", MeasuredValue = "999" },
                new { ParameterId = param2Id, ParameterName = "Param2", MeasuredValue = "999" },
                new { ParameterId = param3Id, ParameterName = "Param3", MeasuredValue = "999" }
            }
        };

        var inspectionResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", inspectionRequest);
        inspectionResponse.EnsureSuccessStatusCode();
        var inspection = await inspectionResponse.Content.ReadFromJsonAsync<InspectionResponse>();

        // Assert - Wait for NCR to be created
        var ncrCreated = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.NonConformanceServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();

            var ncr = await dbContext.NonConformanceReports
                .FirstOrDefaultAsync(n => n.InspectionId == inspection!.InspectionId);

            return ncr != null;
        });

        ncrCreated.Should().BeTrue();

        // Verify NCR suggests Scrap due to many failures
        using var verifyScope = _fixture.NonConformanceServiceProvider.CreateScope();
        var verifyDbContext = verifyScope.ServiceProvider.GetRequiredService<NcrDbContext>();
        var createdNcr = await verifyDbContext.NonConformanceReports
            .FirstOrDefaultAsync(n => n.InspectionId == inspection!.InspectionId);

        createdNcr.Should().NotBeNull();
        createdNcr!.Notes.Should().Contain("SuggestedDisposition: Scrap");
    }

    private static CachedQualityRule CreateCachedRule(Guid productId, Guid parameterId, string name, decimal min, decimal max)
    {
        return new CachedQualityRule
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            ParameterId = parameterId,
            ParameterName = name,
            RuleVersionId = Guid.NewGuid(),
            Version = 1,
            RuleType = RuleType.Range,
            MinValue = min,
            MaxValue = max,
            SyncedAt = DateTime.UtcNow
        };
    }

    private record InspectionResponse(Guid InspectionId);
}

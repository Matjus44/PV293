using System.Net.Http.Json;
using FluentAssertions;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Infrastructure;
using NonConformanceService.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts.Enums;
using Xunit;

namespace QualityControlSystem.E2ETests.Flows;

/// <summary>
/// Tests the Systemic Issue Detection flow:
/// When 3+ NCRs share the same root cause category within 30 days,
/// a systemic issue is detected and reported.
/// </summary>
[Collection("E2E Tests")]
public class SystemicIssueDetectionFlowTests
{
    private readonly E2ETestFixture _fixture;

    public SystemicIssueDetectionFlowTests(E2ETestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task WhenThreeNcrsWithSameRootCauseCategory_ThenSystemicIssueDetected()
    {
        // Arrange - Create 3 different products and set up quality rules that will fail
        var products = new List<(Guid ProductId, Guid ParameterId)>();

        for (int i = 0; i < 3; i++)
        {
            var productId = Guid.NewGuid();
            var parameterId = Guid.NewGuid();
            products.Add((productId, parameterId));

            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            dbContext.CachedQualityRules.Add(new CachedQualityRule
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                ParameterId = parameterId,
                ParameterName = $"SystemicTest{i}",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Range,
                MinValue = 0m,
                MaxValue = 10m, // Narrow range to ensure failure
                SyncedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        // Create 3 failed inspections (which will auto-create NCRs)
        var ncrIds = new List<Guid>();

        foreach (var (productId, parameterId) in products)
        {
            var inspectionRequest = new
            {
                ProductId = productId,
                SourceType = SourceType.Manual,
                Measurements = new[]
                {
                    new { ParameterId = parameterId, ParameterName = "SystemicTest", MeasuredValue = "999" }
                }
            };

            var inspectionResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", inspectionRequest);
            inspectionResponse.EnsureSuccessStatusCode();
            var inspection = await inspectionResponse.Content.ReadFromJsonAsync<InspectionResponse>();

            // Wait for NCR to be created - use direct database query
            Guid? foundNcrId = null;
            var ncrCreated = await E2ETestFixture.WaitForCondition(async () =>
            {
                using var scope = _fixture.NonConformanceServiceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
                var ncr = await dbContext.NonConformanceReports
                    .FirstOrDefaultAsync(n => n.InspectionId == inspection!.InspectionId);
                if (ncr != null)
                {
                    foundNcrId = ncr.Id;
                    return true;
                }
                return false;
            });

            ncrCreated.Should().BeTrue($"NCR should be created for inspection {inspection!.InspectionId}");
            ncrIds.Add(foundNcrId!.Value);

            // Small delay to ensure ordering
            await Task.Delay(100);
        }

        ncrIds.Should().HaveCount(3, "All 3 NCRs should be created");

        // Act - Assign same root cause category to all 3 NCRs
        var rootCauseCategory = RootCauseCategory.Equipment; // Same category for all

        foreach (var ncrId in ncrIds)
        {
            // First assign
            var assignRequest = new { AssignedTo = "Systemic Test Investigator" };
            var assignResponse = await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/assign", assignRequest);
            assignResponse.EnsureSuccessStatusCode();

            // Then record root cause with same category
            var rootCauseRequest = new
            {
                RootCause = "Equipment calibration drift",
                RootCauseCategory = rootCauseCategory
            };
            var rootCauseResponse = await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/root-cause", rootCauseRequest);
            rootCauseResponse.EnsureSuccessStatusCode();
        }

        // Assert - Check that systemic issue is detected
        await Task.Delay(500); // Wait for event processing

        var systemicIssuesResponse = await _fixture.NonConformanceServiceClient.GetAsync("/api/ncr/systemic-issues");
        systemicIssuesResponse.EnsureSuccessStatusCode();

        var systemicIssues = await systemicIssuesResponse.Content.ReadFromJsonAsync<SystemicIssueResponse[]>();
        systemicIssues.Should().NotBeNull();

        var equipmentIssue = systemicIssues!.FirstOrDefault(si => si.RootCauseCategory == rootCauseCategory);
        equipmentIssue.Should().NotBeNull("Systemic issue should be detected for Equipment category");
        equipmentIssue!.OccurrenceCount.Should().BeGreaterThanOrEqualTo(3);
    }

    private record InspectionResponse(Guid InspectionId);
    private record SystemicIssueResponse(RootCauseCategory RootCauseCategory, Guid[] AffectedProductIds, Guid[] NcrIds, int OccurrenceCount);
}

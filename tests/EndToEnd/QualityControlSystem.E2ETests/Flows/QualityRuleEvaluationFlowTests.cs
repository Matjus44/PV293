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
/// Tests quality rule evaluation for all rule types:
/// - Exact: passes only on exact match
/// - Minimum: passes when above threshold
/// - Maximum: passes when below threshold
/// - Tolerance: passes within tolerance band
/// Also tests mixed results scenarios.
/// </summary>
[Collection("E2E Tests")]
public class QualityRuleEvaluationFlowTests
{
    private readonly E2ETestFixture _fixture;

    public QualityRuleEvaluationFlowTests(E2ETestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task RuleType_Exact_PassesOnExactMatch()
    {
        // Arrange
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
                ParameterName = "ExactValue",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Exact,
                ExpectedValue = 42.5m,
                SyncedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        // Act & Assert - Passing case (exact match)
        var passingRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "ExactValue", MeasuredValue = "42.5" }
            }
        };

        var passingResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", passingRequest);
        passingResponse.EnsureSuccessStatusCode();
        var passingResult = await passingResponse.Content.ReadFromJsonAsync<InspectionResponse>();
        passingResult!.Status.Should().Be(InspectionStatus.Passed);

        // Act & Assert - Failing case (not exact)
        var failingRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "ExactValue", MeasuredValue = "42.6" }
            }
        };

        var failingResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", failingRequest);
        failingResponse.EnsureSuccessStatusCode();
        var failingResult = await failingResponse.Content.ReadFromJsonAsync<InspectionResponse>();
        failingResult!.Status.Should().Be(InspectionStatus.Failed);
    }

    [Fact]
    public async Task RuleType_Minimum_PassesWhenAboveThreshold()
    {
        // Arrange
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
                ParameterName = "MinimumValue",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Minimum,
                MinValue = 25m,
                SyncedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        // Act & Assert - Passing case (above minimum)
        var passingRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "MinimumValue", MeasuredValue = "30" }
            }
        };

        var passingResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", passingRequest);
        passingResponse.EnsureSuccessStatusCode();
        var passingResult = await passingResponse.Content.ReadFromJsonAsync<InspectionResponse>();
        passingResult!.Status.Should().Be(InspectionStatus.Passed);

        // Act & Assert - Failing case (below minimum)
        var failingRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "MinimumValue", MeasuredValue = "20" }
            }
        };

        var failingResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", failingRequest);
        failingResponse.EnsureSuccessStatusCode();
        var failingResult = await failingResponse.Content.ReadFromJsonAsync<InspectionResponse>();
        failingResult!.Status.Should().Be(InspectionStatus.Failed);
    }

    [Fact]
    public async Task RuleType_Maximum_PassesWhenBelowThreshold()
    {
        // Arrange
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
                ParameterName = "MaximumValue",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Maximum,
                MaxValue = 75m,
                SyncedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        // Act & Assert - Passing case (below maximum)
        var passingRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "MaximumValue", MeasuredValue = "50" }
            }
        };

        var passingResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", passingRequest);
        passingResponse.EnsureSuccessStatusCode();
        var passingResult = await passingResponse.Content.ReadFromJsonAsync<InspectionResponse>();
        passingResult!.Status.Should().Be(InspectionStatus.Passed);

        // Act & Assert - Failing case (above maximum)
        var failingRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "MaximumValue", MeasuredValue = "80" }
            }
        };

        var failingResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", failingRequest);
        failingResponse.EnsureSuccessStatusCode();
        var failingResult = await failingResponse.Content.ReadFromJsonAsync<InspectionResponse>();
        failingResult!.Status.Should().Be(InspectionStatus.Failed);
    }

    [Fact]
    public async Task RuleType_Tolerance_PassesWithinToleranceBand()
    {
        // Arrange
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
                ParameterName = "ToleranceValue",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Tolerance,
                ExpectedValue = 100m,
                Tolerance = 5m, // Acceptable range: 95-105
                SyncedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        // Act & Assert - Passing case (within tolerance: 100 ± 5)
        var passingRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "ToleranceValue", MeasuredValue = "103" } // 103 is within 100±5
            }
        };

        var passingResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", passingRequest);
        passingResponse.EnsureSuccessStatusCode();
        var passingResult = await passingResponse.Content.ReadFromJsonAsync<InspectionResponse>();
        passingResult!.Status.Should().Be(InspectionStatus.Passed);

        // Act & Assert - Failing case (outside tolerance)
        var failingRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "ToleranceValue", MeasuredValue = "106" } // 106 is outside 100±5
            }
        };

        var failingResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", failingRequest);
        failingResponse.EnsureSuccessStatusCode();
        var failingResult = await failingResponse.Content.ReadFromJsonAsync<InspectionResponse>();
        failingResult!.Status.Should().Be(InspectionStatus.Failed);
    }

    [Fact]
    public async Task MultipleMeasurements_MixedResults_InspectionFails()
    {
        // Arrange - Create 3 parameters with different rules
        var productId = Guid.NewGuid();
        var param1Id = Guid.NewGuid();
        var param2Id = Guid.NewGuid();
        var param3Id = Guid.NewGuid();

        using (var scope = _fixture.InspectionServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();

            // Rule 1: Range 0-100 (will pass)
            dbContext.CachedQualityRules.Add(new CachedQualityRule
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                ParameterId = param1Id,
                ParameterName = "Param1",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Range,
                MinValue = 0m,
                MaxValue = 100m,
                SyncedAt = DateTime.UtcNow
            });

            // Rule 2: Minimum 50 (will pass)
            dbContext.CachedQualityRules.Add(new CachedQualityRule
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                ParameterId = param2Id,
                ParameterName = "Param2",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Minimum,
                MinValue = 50m,
                SyncedAt = DateTime.UtcNow
            });

            // Rule 3: Exact 42 (will fail - we'll send 43)
            dbContext.CachedQualityRules.Add(new CachedQualityRule
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                ParameterId = param3Id,
                ParameterName = "Param3",
                RuleVersionId = Guid.NewGuid(),
                Version = 1,
                RuleType = RuleType.Exact,
                ExpectedValue = 42m,
                SyncedAt = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync();
        }

        // Act - Submit inspection with 2 passing and 1 failing measurement
        var inspectionRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = param1Id, ParameterName = "Param1", MeasuredValue = "50" },  // Pass (within 0-100)
                new { ParameterId = param2Id, ParameterName = "Param2", MeasuredValue = "60" },  // Pass (above 50)
                new { ParameterId = param3Id, ParameterName = "Param3", MeasuredValue = "43" }   // Fail (not exactly 42)
            }
        };

        var inspectionResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", inspectionRequest);
        inspectionResponse.EnsureSuccessStatusCode();
        var result = await inspectionResponse.Content.ReadFromJsonAsync<InspectionResponse>();

        // Assert - Overall inspection should fail
        result!.Status.Should().Be(InspectionStatus.Failed);

        // Verify NCR was created
        var ncrCreated = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.NonConformanceServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports
                .FirstOrDefaultAsync(n => n.InspectionId == result.InspectionId);
            return ncr != null;
        });

        ncrCreated.Should().BeTrue("NCR should be created when any measurement fails");
    }

    private record InspectionResponse(Guid InspectionId, InspectionStatus Status);
}

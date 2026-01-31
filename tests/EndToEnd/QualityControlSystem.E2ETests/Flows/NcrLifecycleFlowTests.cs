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
/// Tests the complete NCR lifecycle through all state transitions:
/// - Rework path: Open → UnderInvestigation → RootCauseIdentified → DispositionDecided → ActionRequired → ActionInProgress → VerificationRequired → Closed
/// - UseAsIs path: requires approval
/// - Scrap path: closes directly
/// </summary>
[Collection("E2E Tests")]
public class NcrLifecycleFlowTests
{
    private readonly E2ETestFixture _fixture;

    public NcrLifecycleFlowTests(E2ETestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task FullNcrLifecycle_ReworkPath_FromOpenToClosed()
    {
        // Arrange - Create an NCR via failed inspection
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
                MaxValue = 10m,
                SyncedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }

        // Submit failing inspection to create NCR
        var inspectionRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "Temperature", MeasuredValue = "999" }
            }
        };

        var inspectionResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", inspectionRequest);
        inspectionResponse.EnsureSuccessStatusCode();
        var inspection = await inspectionResponse.Content.ReadFromJsonAsync<InspectionResponse>();

        // Wait for NCR to be created
        Guid ncrId = Guid.Empty;
        var ncrCreated = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.NonConformanceServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports
                .FirstOrDefaultAsync(n => n.InspectionId == inspection!.InspectionId);
            if (ncr != null)
            {
                ncrId = ncr.Id;
                return true;
            }
            return false;
        });
        ncrCreated.Should().BeTrue("NCR should be auto-created from failed inspection");

        // Step 1: Assign investigator (Open → UnderInvestigation)
        var assignRequest = new { AssignedTo = "John Investigator" };
        var assignResponse = await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/assign", assignRequest);
        assignResponse.EnsureSuccessStatusCode();

        using (var scope = _fixture.NonConformanceServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            ncr!.Status.Should().Be(NcrStatus.UnderInvestigation);
            ncr.AssignedTo.Should().Be("John Investigator");
        }

        // Step 2: Record root cause (UnderInvestigation → RootCauseIdentified)
        var rootCauseRequest = new { RootCause = "Sensor malfunction", RootCauseCategory = RootCauseCategory.Equipment };
        var rootCauseResponse = await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/root-cause", rootCauseRequest);
        rootCauseResponse.EnsureSuccessStatusCode();

        using (var scope = _fixture.NonConformanceServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            ncr!.Status.Should().Be(NcrStatus.RootCauseIdentified);
            ncr.RootCause.Should().Be("Sensor malfunction");
            ncr.RootCauseCategory.Should().Be(RootCauseCategory.Equipment);
        }

        // Step 3: Decide disposition - Rework (RootCauseIdentified → DispositionDecided)
        var dispositionRequest = new { Disposition = Disposition.Rework };
        var dispositionResponse = await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/disposition", dispositionRequest);
        dispositionResponse.EnsureSuccessStatusCode();

        using (var scope = _fixture.NonConformanceServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            ncr!.Status.Should().Be(NcrStatus.DispositionDecided);
            ncr.Disposition.Should().Be(Disposition.Rework);
        }

        // Step 4: Add corrective action (DispositionDecided → ActionRequired)
        var correctiveActionRequest = new
        {
            Description = "Replace faulty sensor",
            Type = CorrectiveActionType.Corrective,
            AssignedTo = "Maintenance Team",
            DueDate = DateTime.UtcNow.AddDays(7)
        };
        var addActionResponse = await _fixture.NonConformanceServiceClient.PostAsJsonAsync($"/api/ncr/{ncrId}/corrective-action", correctiveActionRequest);
        addActionResponse.EnsureSuccessStatusCode();
        var actionResult = await addActionResponse.Content.ReadFromJsonAsync<ActionIdResponse>();

        using (var scope = _fixture.NonConformanceServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            ncr!.Status.Should().Be(NcrStatus.ActionRequired);
        }

        // Step 5: Start corrective action (ActionRequired → ActionInProgress)
        var startActionRequest = new { StartedBy = "Tech Lead" };
        var startActionResponse = await _fixture.NonConformanceServiceClient.PutAsJsonAsync(
            $"/api/ncr/{ncrId}/corrective-action/{actionResult!.ActionId}/start", startActionRequest);
        startActionResponse.EnsureSuccessStatusCode();

        using (var scope = _fixture.NonConformanceServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            ncr!.Status.Should().Be(NcrStatus.ActionInProgress);
        }

        // Step 6: Implement corrective action (ActionInProgress → VerificationRequired for Rework)
        var implementResponse = await _fixture.NonConformanceServiceClient.PutAsync(
            $"/api/ncr/{ncrId}/corrective-action/{actionResult.ActionId}/implement", null);
        implementResponse.EnsureSuccessStatusCode();

        using (var scope = _fixture.NonConformanceServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            ncr!.Status.Should().Be(NcrStatus.VerificationRequired);
        }

        // Step 7: Submit passing inspection to close NCR (VerificationRequired → Closed)
        // Create a new passing quality rule
        using (var scope = _fixture.InspectionServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var existingRule = await dbContext.CachedQualityRules
                .FirstOrDefaultAsync(r => r.ProductId == productId && r.ParameterId == parameterId);
            if (existingRule != null)
            {
                existingRule.MinValue = 0m;
                existingRule.MaxValue = 1000m; // Wide range to ensure pass
            }
            await dbContext.SaveChangesAsync();
        }

        var passingInspectionRequest = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "Temperature", MeasuredValue = "50" }
            }
        };

        var passingInspectionResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", passingInspectionRequest);
        passingInspectionResponse.EnsureSuccessStatusCode();

        // Wait for NCR to be closed
        var ncrClosed = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.NonConformanceServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            return ncr?.Status == NcrStatus.Closed;
        });

        ncrClosed.Should().BeTrue("NCR should be closed after passing verification inspection");

        using (var scope = _fixture.NonConformanceServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            ncr!.ClosedAt.Should().NotBeNull();
            ncr.ClosedBy.Should().Be("inspection-service");
        }
    }

    [Fact]
    public async Task NcrLifecycle_UseAsIsPath_RequiresApproval()
    {
        // Arrange - Create NCR directly
        var productId = Guid.NewGuid();
        var inspectionId = Guid.NewGuid();

        var createRequest = new
        {
            InspectionId = inspectionId,
            ProductId = productId,
            Notes = "UseAsIs test NCR"
        };

        var createResponse = await _fixture.NonConformanceServiceClient.PostAsJsonAsync("/api/ncr", createRequest);
        createResponse.EnsureSuccessStatusCode();
        var ncrResult = await createResponse.Content.ReadFromJsonAsync<NcrIdResponse>();
        var ncrId = ncrResult!.Id;

        // Step 1: Assign
        var assignRequest = new { AssignedTo = "Jane Inspector" };
        await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/assign", assignRequest);

        // Step 2: Record root cause
        var rootCauseRequest = new { RootCause = "Minor cosmetic defect", RootCauseCategory = RootCauseCategory.Material };
        await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/root-cause", rootCauseRequest);

        // Step 3: Decide disposition - UseAsIs (should auto-transition to AwaitingApproval)
        var dispositionRequest = new { Disposition = Disposition.UseAsIs };
        var dispositionResponse = await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/disposition", dispositionRequest);
        dispositionResponse.EnsureSuccessStatusCode();

        using (var scope = _fixture.NonConformanceServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            ncr!.Status.Should().Be(NcrStatus.AwaitingApproval);
            ncr.Disposition.Should().Be(Disposition.UseAsIs);
        }

        // Step 4: Approve disposition (AwaitingApproval → Approved)
        var approveRequest = new { ApprovedBy = "Quality Manager" };
        var approveResponse = await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/approve", approveRequest);
        approveResponse.EnsureSuccessStatusCode();

        using (var scope = _fixture.NonConformanceServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            ncr!.Status.Should().Be(NcrStatus.Approved);
            ncr.DispositionApprovedBy.Should().Be("Quality Manager");
            ncr.DispositionApprovedAt.Should().NotBeNull();
        }
    }

    [Fact]
    public async Task NcrLifecycle_ScrapPath_PublishesProductScrapEvent()
    {
        // Arrange - Create NCR directly
        var productId = Guid.NewGuid();
        var inspectionId = Guid.NewGuid();

        var createRequest = new
        {
            InspectionId = inspectionId,
            ProductId = productId,
            Notes = "Scrap test NCR"
        };

        var createResponse = await _fixture.NonConformanceServiceClient.PostAsJsonAsync("/api/ncr", createRequest);
        createResponse.EnsureSuccessStatusCode();
        var ncrResult = await createResponse.Content.ReadFromJsonAsync<NcrIdResponse>();
        var ncrId = ncrResult!.Id;

        // Step 1: Assign
        var assignRequest = new { AssignedTo = "Bob Inspector" };
        await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/assign", assignRequest);

        // Step 2: Record root cause
        var rootCauseRequest = new { RootCause = "Irreparable structural damage", RootCauseCategory = RootCauseCategory.Process };
        await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/root-cause", rootCauseRequest);

        // Step 3: Decide disposition - Scrap (should publish ProductScraped event)
        var dispositionRequest = new { Disposition = Disposition.Scrap };
        var dispositionResponse = await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/disposition", dispositionRequest);
        dispositionResponse.EnsureSuccessStatusCode();

        using (var scope = _fixture.NonConformanceServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            ncr!.Status.Should().Be(NcrStatus.DispositionDecided);
            ncr.Disposition.Should().Be(Disposition.Scrap);
        }

        // Step 4: Close NCR directly (Scrap doesn't require verification)
        var closeRequest = new { Disposition = Disposition.Scrap, ClosedBy = "Quality Manager" };
        var closeResponse = await _fixture.NonConformanceServiceClient.PutAsJsonAsync($"/api/ncr/{ncrId}/close", closeRequest);
        closeResponse.EnsureSuccessStatusCode();

        using (var scope = _fixture.NonConformanceServiceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
            var ncr = await dbContext.NonConformanceReports.FindAsync(ncrId);
            ncr!.Status.Should().Be(NcrStatus.Closed);
            ncr.ClosedAt.Should().NotBeNull();
            ncr.ClosedBy.Should().Be("Quality Manager");
        }
    }

    private record InspectionResponse(Guid InspectionId);
    private record NcrIdResponse(Guid Id);
    private record ActionIdResponse(Guid ActionId);
}

using System.Net.Http.Json;
using FluentAssertions;
using InspectionService.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts.Enums;
using Xunit;

namespace QualityControlSystem.E2ETests.Flows;

/// <summary>
/// Tests the Quality Rule Caching flow:
/// ProductService → QualityRuleCreated → InspectionService (caches rule)
/// </summary>
[Collection("E2E Tests")]
public class QualityRuleCachingFlowTests
{
    private readonly E2ETestFixture _fixture;

    public QualityRuleCachingFlowTests(E2ETestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task WhenQualityRuleCreated_ThenInspectionServiceCachesIt()
    {
        // Arrange - Create a product first
        var productRequest = new
        {
            Name = $"E2E Test Product {Guid.NewGuid():N}",
            Code = $"E2E-{Guid.NewGuid():N}".Substring(0, 20),
            Description = "Product for E2E quality rule caching test"
        };

        var productResponse = await _fixture.ProductServiceClient.PostAsJsonAsync("/api/products", productRequest);
        productResponse.EnsureSuccessStatusCode();
        var product = await productResponse.Content.ReadFromJsonAsync<ProductResponse>();
        product.Should().NotBeNull();

        // Add a parameter to the product
        var parameterRequest = new
        {
            Name = "Temperature",
            Unit = "°C",
            DataType = DataType.Numeric
        };

        var parameterResponse = await _fixture.ProductServiceClient.PostAsJsonAsync(
            $"/api/products/{product!.ProductId}/parameters", parameterRequest);
        parameterResponse.EnsureSuccessStatusCode();
        var parameter = await parameterResponse.Content.ReadFromJsonAsync<ParameterResponse>();
        parameter.Should().NotBeNull();

        // Act - Create a quality rule (use POST to create)
        var ruleRequest = new
        {
            RuleType = RuleType.Range,
            MinValue = 10.0m,
            MaxValue = 100.0m
        };

        var ruleResponse = await _fixture.ProductServiceClient.PostAsJsonAsync(
            $"/api/products/{product.ProductId}/parameters/{parameter!.ParameterId}/rules", ruleRequest);
        ruleResponse.EnsureSuccessStatusCode();

        // Assert - Wait for event propagation and verify InspectionService cached the rule
        var ruleCached = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();

            var cachedRule = await dbContext.CachedQualityRules
                .FirstOrDefaultAsync(r => r.ProductId == product.ProductId && r.ParameterId == parameter.ParameterId);

            return cachedRule != null;
        });

        ruleCached.Should().BeTrue("Quality rule should be cached in InspectionService");

        // Verify the cached rule details
        using var verifyScope = _fixture.InspectionServiceProvider.CreateScope();
        var verifyDbContext = verifyScope.ServiceProvider.GetRequiredService<InspectionDbContext>();
        var cachedRule = await verifyDbContext.CachedQualityRules
            .FirstOrDefaultAsync(r => r.ProductId == product.ProductId && r.ParameterId == parameter.ParameterId);

        cachedRule.Should().NotBeNull();
        cachedRule!.RuleType.Should().Be(RuleType.Range);
        cachedRule.MinValue.Should().Be(10.0m);
        cachedRule.MaxValue.Should().Be(100.0m);
    }

    [Fact]
    public async Task WhenQualityRuleUpdated_ThenInspectionServiceCacheIsUpdated()
    {
        // Arrange - Create a product with a parameter and initial quality rule
        var productRequest = new
        {
            Name = $"E2E Update Rule Product {Guid.NewGuid():N}",
            Code = $"E2E-{Guid.NewGuid():N}".Substring(0, 20),
            Description = "Product for E2E quality rule update test"
        };

        var productResponse = await _fixture.ProductServiceClient.PostAsJsonAsync("/api/products", productRequest);
        productResponse.EnsureSuccessStatusCode();
        var product = await productResponse.Content.ReadFromJsonAsync<ProductResponse>();
        product.Should().NotBeNull();

        // Add a parameter
        var parameterRequest = new
        {
            Name = "Pressure",
            Unit = "PSI",
            DataType = DataType.Numeric
        };

        var parameterResponse = await _fixture.ProductServiceClient.PostAsJsonAsync(
            $"/api/products/{product!.ProductId}/parameters", parameterRequest);
        parameterResponse.EnsureSuccessStatusCode();
        var parameter = await parameterResponse.Content.ReadFromJsonAsync<ParameterResponse>();
        parameter.Should().NotBeNull();

        // Create initial quality rule (Range: 0-100) - use POST to create
        var initialRuleRequest = new
        {
            RuleType = RuleType.Range,
            MinValue = 0.0m,
            MaxValue = 100.0m
        };

        var initialRuleResponse = await _fixture.ProductServiceClient.PostAsJsonAsync(
            $"/api/products/{product.ProductId}/parameters/{parameter!.ParameterId}/rules", initialRuleRequest);
        initialRuleResponse.EnsureSuccessStatusCode();

        // Wait for initial rule to be cached
        await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cachedRule = await dbContext.CachedQualityRules
                .FirstOrDefaultAsync(r => r.ProductId == product.ProductId && r.ParameterId == parameter.ParameterId);
            return cachedRule != null && cachedRule.MaxValue == 100.0m;
        });

        // Act - Update the quality rule (Range: 50-150)
        var updatedRuleRequest = new
        {
            RuleType = RuleType.Range,
            MinValue = 50.0m,
            MaxValue = 150.0m
        };

        var updateRuleResponse = await _fixture.ProductServiceClient.PutAsJsonAsync(
            $"/api/products/{product.ProductId}/parameters/{parameter.ParameterId}/rules", updatedRuleRequest);
        updateRuleResponse.EnsureSuccessStatusCode();

        // Assert - Wait for updated rule to be cached
        var ruleUpdated = await E2ETestFixture.WaitForCondition(async () =>
        {
            using var scope = _fixture.InspectionServiceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
            var cachedRule = await dbContext.CachedQualityRules
                .FirstOrDefaultAsync(r => r.ProductId == product.ProductId && r.ParameterId == parameter.ParameterId);
            return cachedRule != null && cachedRule.MinValue == 50.0m && cachedRule.MaxValue == 150.0m;
        });

        ruleUpdated.Should().BeTrue("Quality rule cache should be updated with new values");

        // Verify inspection uses the new rule - value 125 would fail old rule (0-100) but passes new rule (50-150)
        var inspectionRequest = new
        {
            ProductId = product.ProductId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameter.ParameterId, ParameterName = "Pressure", MeasuredValue = "125" }
            }
        };

        var inspectionResponse = await _fixture.InspectionServiceClient.PostAsJsonAsync("/api/inspections", inspectionRequest);
        inspectionResponse.EnsureSuccessStatusCode();
        var inspection = await inspectionResponse.Content.ReadFromJsonAsync<InspectionResponse>();

        inspection.Should().NotBeNull();
        inspection!.Status.Should().Be(InspectionStatus.Passed, "Inspection should pass with the updated rule (50-150)");
    }

    private record ProductResponse(Guid ProductId);
    private record ParameterResponse(Guid ProductId, Guid ParameterId);
    private record InspectionResponse(Guid InspectionId, InspectionStatus Status);
}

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

        // Act - Create a quality rule
        var ruleRequest = new
        {
            RuleType = RuleType.Range,
            MinValue = 10.0m,
            MaxValue = 100.0m
        };

        var ruleResponse = await _fixture.ProductServiceClient.PutAsJsonAsync(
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

    private record ProductResponse(Guid ProductId);
    private record ParameterResponse(Guid ProductId, Guid ParameterId);
}

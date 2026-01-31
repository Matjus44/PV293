using FluentAssertions;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Features.Consumers;
using InspectionService.Api.Infrastructure;
using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;
using Tests.Shared.Builders;
using Xunit;

namespace InspectionService.UnitTests.Consumers;

public class HandleQualityRuleCreatedTests : IAsyncDisposable
{
    private readonly ITestHarness _harness;
    private readonly InspectionDbContext _dbContext;
    private readonly IServiceScope _scope;

    public HandleQualityRuleCreatedTests()
    {
        var services = new ServiceCollection();

        // Configure in-memory database with shared name
        var databaseName = $"InspectionTestDb_{Guid.NewGuid()}";
        services.AddDbContext<InspectionDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));

        services.AddSingleton(Substitute.For<ILogger<HandleQualityRuleCreated>>());

        // Configure MassTransit test harness
        services.AddMassTransitTestHarness(cfg =>
        {
            cfg.AddConsumer<HandleQualityRuleCreated>();
        });

        var provider = services.BuildServiceProvider(true);
        _harness = provider.GetRequiredService<ITestHarness>();
        _scope = provider.CreateScope();
        _dbContext = _scope.ServiceProvider.GetRequiredService<InspectionDbContext>();
    }

    public async ValueTask DisposeAsync()
    {
        await _harness.Stop();
        await _dbContext.DisposeAsync();
        _scope.Dispose();
    }

    [Fact]
    public async Task Consume_ShouldCacheNewQualityRule()
    {
        // Arrange
        await _harness.Start();

        var productId = Guid.NewGuid();
        var parameterId = Guid.NewGuid();
        var message = TestDataBuilders.QualityRuleCreated()
            .WithProductId(productId)
            .WithParameterId(parameterId)
            .WithRange(10m, 100m)
            .Build();

        // Act
        await _harness.Bus.Publish(message);

        // Assert
        var consumed = await _harness.Consumed.Any<QualityRuleCreated>();
        consumed.Should().BeTrue();

        var cachedRule = await _dbContext.CachedQualityRules
            .FirstOrDefaultAsync(r => r.ProductId == productId && r.ParameterId == parameterId);

        cachedRule.Should().NotBeNull();
        cachedRule!.RuleType.Should().Be(RuleType.Range);
        cachedRule.MinValue.Should().Be(10m);
        cachedRule.MaxValue.Should().Be(100m);
    }

    [Fact]
    public async Task Consume_ShouldReplaceExistingRule_WhenRuleAlreadyExists()
    {
        // Arrange
        await _harness.Start();

        var productId = Guid.NewGuid();
        var parameterId = Guid.NewGuid();

        // Add existing rule
        var existingRule = new CachedQualityRule
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            ParameterId = parameterId,
            ParameterName = "OldRule",
            RuleVersionId = Guid.NewGuid(),
            Version = 1,
            RuleType = RuleType.Range,
            MinValue = 0m,
            MaxValue = 50m,
            SyncedAt = DateTime.UtcNow.AddDays(-1)
        };
        _dbContext.CachedQualityRules.Add(existingRule);
        await _dbContext.SaveChangesAsync();

        var message = TestDataBuilders.QualityRuleCreated()
            .WithProductId(productId)
            .WithParameterId(parameterId)
            .WithVersion(2)
            .WithRange(10m, 200m)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<QualityRuleCreated>();

        // Assert
        var rules = await _dbContext.CachedQualityRules
            .Where(r => r.ProductId == productId && r.ParameterId == parameterId)
            .ToListAsync();

        rules.Should().HaveCount(1);
        rules[0].Version.Should().Be(2);
        rules[0].MaxValue.Should().Be(200m);
    }

    [Fact]
    public async Task Consume_ShouldHandleDifferentRuleTypes()
    {
        // Arrange
        await _harness.Start();

        var productId = Guid.NewGuid();
        var parameterId = Guid.NewGuid();
        var message = TestDataBuilders.QualityRuleCreated()
            .WithProductId(productId)
            .WithParameterId(parameterId)
            .WithTolerance(50m, 5m)
            .Build();

        // Act
        await _harness.Bus.Publish(message);
        await _harness.Consumed.Any<QualityRuleCreated>();

        // Assert
        var cachedRule = await _dbContext.CachedQualityRules
            .FirstOrDefaultAsync(r => r.ProductId == productId);

        cachedRule.Should().NotBeNull();
        cachedRule!.RuleType.Should().Be(RuleType.Tolerance);
        cachedRule.ExpectedValue.Should().Be(50m);
        cachedRule.Tolerance.Should().Be(5m);
    }
}

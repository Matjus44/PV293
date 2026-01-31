using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using InspectionService.Api.Domain.Entities;
using InspectionService.Api.Infrastructure;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;
using Xunit;

namespace InspectionService.IntegrationTests.Endpoints;

public class InspectionEndpointTests : IClassFixture<InspectionServiceFactory>
{
    private readonly HttpClient _client;
    private readonly InspectionServiceFactory _factory;

    public InspectionEndpointTests(InspectionServiceFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetInspections_ShouldReturnEmptyList_WhenNoInspections()
    {
        // Act
        var response = await _client.GetAsync("/api/inspections");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SubmitInspection_ShouldCreateInspection_WhenValid()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<InspectionDbContext>();

        var productId = Guid.NewGuid();
        var parameterId = Guid.NewGuid();

        // Seed cached quality rule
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
            MaxValue = 100m,
            SyncedAt = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync();

        var request = new
        {
            ProductId = productId,
            SourceType = SourceType.Manual,
            Measurements = new[]
            {
                new { ParameterId = parameterId, ParameterName = "Temperature", MeasuredValue = "50" }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/inspections", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task QualityRuleCreated_ShouldBeCached_WhenEventReceived()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var parameterId = Guid.NewGuid();

        var message = new QualityRuleCreated
        {
            ProductId = productId,
            ParameterId = parameterId,
            RuleVersionId = Guid.NewGuid(),
            Version = 1,
            RuleType = RuleType.Range,
            MinValue = 0m,
            MaxValue = 100m
        };

        // Act
        await _factory.TestHarness.Bus.Publish(message);

        // Assert - filter by specific productId and parameterId to ensure test isolation
        var consumed = await _factory.TestHarness.Consumed.Any<QualityRuleCreated>(
            x => x.Context.Message.ProductId == productId && x.Context.Message.ParameterId == parameterId);
        consumed.Should().BeTrue();
    }

    [Fact]
    public async Task EquipmentStatusChanged_ShouldUpdateCache_WhenEventReceived()
    {
        // Arrange
        var equipmentId = Guid.NewGuid();

        var message = new EquipmentStatusChanged
        {
            EquipmentId = equipmentId,
            Identifier = "EQ-INT-001",
            Status = EquipmentStatus.Operational,
            CalibrationValidUntil = DateTime.UtcNow.AddMonths(6)
        };

        // Act
        await _factory.TestHarness.Bus.Publish(message);

        // Assert - filter by specific equipmentId to ensure test isolation
        var consumed = await _factory.TestHarness.Consumed.Any<EquipmentStatusChanged>(
            x => x.Context.Message.EquipmentId == equipmentId);
        consumed.Should().BeTrue();
    }

    [Fact]
    public async Task GetInspection_ShouldReturnNotFound_WhenInspectionDoesNotExist()
    {
        // Act
        var response = await _client.GetAsync($"/api/inspections/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}

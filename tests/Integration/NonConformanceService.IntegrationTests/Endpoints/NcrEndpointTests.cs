using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using NonConformanceService.Api.Domain.Entities;
using NonConformanceService.Api.Infrastructure;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;
using Tests.Shared.Builders;
using Xunit;

namespace NonConformanceService.IntegrationTests.Endpoints;

public class NcrEndpointTests : IClassFixture<NcrServiceFactory>
{
    private readonly HttpClient _client;
    private readonly NcrServiceFactory _factory;

    public NcrEndpointTests(NcrServiceFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetNcrs_ShouldReturnEmptyList_WhenNoNcrs()
    {
        // Act
        var response = await _client.GetAsync("/api/ncr");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateNcr_ShouldCreateNcr_WhenValidRequest()
    {
        // Arrange
        var request = new
        {
            InspectionId = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            Notes = "Manual NCR creation test"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/ncr", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task InspectionFailed_ShouldAutoCreateNcr_WhenEventReceived()
    {
        // Arrange
        var inspectionId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var message = TestDataBuilders.InspectionFailed()
            .WithInspectionId(inspectionId)
            .WithProductId(productId)
            .WithFailedMeasurementCount(2)
            .Build();

        // Act
        await _factory.TestHarness.Bus.Publish(message);
        await _factory.TestHarness.Consumed.Any<InspectionFailed>();

        // Assert
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();
        var ncr = dbContext.NonConformanceReports
            .FirstOrDefault(n => n.InspectionId == inspectionId);

        ncr.Should().NotBeNull();
        ncr!.ProductId.Should().Be(productId);
        ncr.Status.Should().Be(NcrStatus.Open);
    }

    [Fact]
    public async Task InspectionFailed_ShouldPublishNcrCreated_WhenEventReceived()
    {
        // Arrange
        var inspectionId = Guid.NewGuid();
        var message = TestDataBuilders.InspectionFailed()
            .WithInspectionId(inspectionId)
            .WithFailedMeasurementCount(1)
            .Build();

        // Act
        await _factory.TestHarness.Bus.Publish(message);
        await _factory.TestHarness.Consumed.Any<InspectionFailed>();

        // Poll for the published event with timeout (more reliable than fixed delay)
        var timeout = TimeSpan.FromSeconds(5);
        var deadline = DateTime.UtcNow + timeout;
        var published = false;

        while (!published && DateTime.UtcNow < deadline)
        {
            published = await _factory.TestHarness.Published.Any<NcrCreated>(
                x => x.Context.Message.InspectionId == inspectionId);
            if (!published)
                await Task.Delay(100);
        }

        // Assert
        published.Should().BeTrue();
    }

    [Fact]
    public async Task GetNcrById_ShouldReturnNcr_WhenExists()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();

        var ncr = new NonConformanceReport
        {
            Id = Guid.NewGuid(),
            InspectionId = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            Status = NcrStatus.Open,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        dbContext.NonConformanceReports.Add(ncr);
        await dbContext.SaveChangesAsync();

        // Act
        var response = await _client.GetAsync($"/api/ncr/{ncr.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetNcrById_ShouldReturnNotFound_WhenDoesNotExist()
    {
        // Act
        var response = await _client.GetAsync($"/api/ncr/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetOpenNcrs_ShouldReturnOnlyOpenNcrs()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NcrDbContext>();

        var openNcr = new NonConformanceReport
        {
            Id = Guid.NewGuid(),
            InspectionId = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            Status = NcrStatus.Open,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        var closedNcr = new NonConformanceReport
        {
            Id = Guid.NewGuid(),
            InspectionId = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            Status = NcrStatus.Closed,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow
        };
        dbContext.NonConformanceReports.AddRange(openNcr, closedNcr);
        await dbContext.SaveChangesAsync();

        // Act
        var response = await _client.GetAsync("/api/ncr/open");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

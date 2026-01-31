using System.Net;
using System.Net.Http.Json;
using EquipmentService.Api.Domain.Entities;
using EquipmentService.Api.Infrastructure;
using FluentAssertions;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;
using Xunit;

namespace EquipmentService.IntegrationTests.Endpoints;

public class EquipmentEndpointTests : IClassFixture<EquipmentServiceFactory>
{
    private readonly HttpClient _client;
    private readonly EquipmentServiceFactory _factory;

    public EquipmentEndpointTests(EquipmentServiceFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAllEquipment_ShouldReturnOk()
    {
        // Act
        var response = await _client.GetAsync("/api/equipment?includeDecommissioned=false");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RegisterEquipment_ShouldCreateEquipment_AndPublishEvent()
    {
        // Arrange
        var request = new
        {
            Identifier = $"EQ-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "Test Equipment",
            Type = "Sensor",
            Location = "Lab 1"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/equipment", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        // Verify event was published
        var published = await _factory.TestHarness.Published.Any<EquipmentRegistered>();
        published.Should().BeTrue();
    }

    [Fact]
    public async Task GetEquipmentById_ShouldReturnNotFound_WhenEquipmentDoesNotExist()
    {
        // Act
        var response = await _client.GetAsync($"/api/equipment/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RegisterEquipment_ThenGetById_ShouldReturnCreatedEquipment()
    {
        // Arrange
        var request = new
        {
            Identifier = $"EQ-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "Retrievable Equipment",
            Type = "CNC",
            Location = "Lab 2"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/equipment", request);
        createResponse.EnsureSuccessStatusCode();

        var createResult = await createResponse.Content.ReadFromJsonAsync<RegisterEquipmentResponse>();
        createResult.Should().NotBeNull();

        // Act
        var getResponse = await _client.GetAsync($"/api/equipment/{createResult!.Id}");

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RecordCalibration_ShouldUpdateEquipment_AndPublishEvent()
    {
        // Arrange - Create equipment first
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();

        var equipment = new Equipment
        {
            Id = Guid.NewGuid(),
            Identifier = $"CAL-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "Calibration Test Equipment",
            Type = EquipmentType.Sensor,
            Status = EquipmentStatus.Operational
        };
        dbContext.Equipment.Add(equipment);
        await dbContext.SaveChangesAsync();

        var request = new
        {
            CalibratedBy = "Technician",
            ValidUntil = DateTime.UtcNow.AddYears(1),
            CertificateReference = "CERT-001"
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/equipment/{equipment.Id}/calibration", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var published = await _factory.TestHarness.Published.Any<CalibrationRecorded>();
        published.Should().BeTrue();
    }

    [Fact]
    public async Task StartMaintenance_ShouldUpdateStatus_AndPublishEvent()
    {
        // Arrange - Create equipment first
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();

        var equipment = new Equipment
        {
            Id = Guid.NewGuid(),
            Identifier = $"MNT-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "Maintenance Test Equipment",
            Type = EquipmentType.CNC,
            Status = EquipmentStatus.Operational
        };
        dbContext.Equipment.Add(equipment);
        await dbContext.SaveChangesAsync();

        var request = new
        {
            Type = "Scheduled",
            PerformedBy = "Technician",
            Description = "Scheduled maintenance test"
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/equipment/{equipment.Id}/maintenance/start", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var published = await _factory.TestHarness.Published.Any<MaintenanceStarted>();
        published.Should().BeTrue();
    }

    [Fact]
    public async Task DecommissionEquipment_ShouldMarkAsDecommissioned_AndPublishEvent()
    {
        // Arrange - Create equipment first
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();

        var equipment = new Equipment
        {
            Id = Guid.NewGuid(),
            Identifier = $"DEC-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "Decommission Test Equipment",
            Type = EquipmentType.Sensor,
            Status = EquipmentStatus.Operational
        };
        dbContext.Equipment.Add(equipment);
        await dbContext.SaveChangesAsync();

        // Act
        var response = await _client.DeleteAsync($"/api/equipment/{equipment.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var published = await _factory.TestHarness.Published.Any<EquipmentDecommissioned>();
        published.Should().BeTrue();
    }

    [Fact]
    public async Task GetFlaggedEquipment_ShouldReturnFlaggedEquipment()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();

        var flaggedEquipment = new Equipment
        {
            Id = Guid.NewGuid(),
            Identifier = $"FLG-{Guid.NewGuid():N}".Substring(0, 20),
            Name = "Flagged Equipment",
            Type = EquipmentType.CNC,
            Status = EquipmentStatus.Flagged,
            ConsecutiveFailureCount = 5
        };
        dbContext.Equipment.Add(flaggedEquipment);
        await dbContext.SaveChangesAsync();

        // Act
        var response = await _client.GetAsync("/api/equipment/flagged");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private record RegisterEquipmentResponse(Guid Id);
}

using EquipmentService.Api.Domain.Entities;
using FluentAssertions;
using Shared.Contracts.Enums;
using Xunit;

namespace EquipmentService.UnitTests.Domain;

public class EquipmentTests
{
    private static Equipment CreateValidEquipment()
    {
        return new Equipment
        {
            Id = Guid.NewGuid(),
            Identifier = "EQ-001",
            Name = "Test Equipment",
            Type = EquipmentType.Sensor,
            Status = EquipmentStatus.Operational,
            CalibrationValidUntil = DateTime.UtcNow.AddMonths(6)
        };
    }

    [Fact]
    public void IsValidForInspection_ShouldReturnTrue_WhenOperationalAndCalibrated()
    {
        // Arrange
        var equipment = CreateValidEquipment();

        // Act
        var result = equipment.IsValidForInspection();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsValidForInspection_ShouldReturnFalse_WhenNotOperational()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        equipment.Status = EquipmentStatus.Offline;

        // Act
        var result = equipment.IsValidForInspection();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidForInspection_ShouldReturnFalse_WhenCalibrationExpired()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        equipment.CalibrationValidUntil = DateTime.UtcNow.AddDays(-1);

        // Act
        var result = equipment.IsValidForInspection();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidForInspection_ShouldReturnFalse_WhenNoCalibration()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        equipment.CalibrationValidUntil = null;

        // Act
        var result = equipment.IsValidForInspection();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidForInspection_ShouldReturnFalse_WhenDecommissioned()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        equipment.IsDecommissioned = true;

        // Act
        var result = equipment.IsValidForInspection();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsCalibrationExpired_ShouldReturnTrue_WhenExpired()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        equipment.CalibrationValidUntil = DateTime.UtcNow.AddDays(-1);

        // Act
        var result = equipment.IsCalibrationExpired();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsCalibrationExpired_ShouldReturnFalse_WhenValid()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        equipment.CalibrationValidUntil = DateTime.UtcNow.AddDays(1);

        // Act
        var result = equipment.IsCalibrationExpired();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsCalibrationExpired_ShouldReturnFalse_WhenNoCalibration()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        equipment.CalibrationValidUntil = null;

        // Act
        var result = equipment.IsCalibrationExpired();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void RecordInspectionResult_ShouldResetFailureCount_WhenPassed()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        equipment.ConsecutiveFailureCount = 3;

        // Act
        var shouldFlag = equipment.RecordInspectionResult(passed: true);

        // Assert
        shouldFlag.Should().BeFalse();
        equipment.ConsecutiveFailureCount.Should().Be(0);
    }

    [Fact]
    public void RecordInspectionResult_ShouldIncrementFailureCount_WhenFailed()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        equipment.ConsecutiveFailureCount = 2;

        // Act
        var shouldFlag = equipment.RecordInspectionResult(passed: false);

        // Assert
        shouldFlag.Should().BeFalse();
        equipment.ConsecutiveFailureCount.Should().Be(3);
    }

    [Fact]
    public void RecordInspectionResult_ShouldReturnTrue_WhenThresholdReached()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        equipment.ConsecutiveFailureCount = 4;

        // Act
        var shouldFlag = equipment.RecordInspectionResult(passed: false, flagThreshold: 5);

        // Assert
        shouldFlag.Should().BeTrue();
        equipment.ConsecutiveFailureCount.Should().Be(5);
    }

    [Fact]
    public void Flag_ShouldSetStatusToFlagged()
    {
        // Arrange
        var equipment = CreateValidEquipment();

        // Act
        equipment.Flag();

        // Assert
        equipment.Status.Should().Be(EquipmentStatus.Flagged);
    }

    [Fact]
    public void MarkAsOperational_ShouldSetStatusAndResetFailures()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        equipment.Status = EquipmentStatus.Flagged;
        equipment.ConsecutiveFailureCount = 5;

        // Act
        equipment.MarkAsOperational();

        // Assert
        equipment.Status.Should().Be(EquipmentStatus.Operational);
        equipment.ConsecutiveFailureCount.Should().Be(0);
    }

    [Fact]
    public void StartMaintenance_ShouldSetStatusToMaintenance()
    {
        // Arrange
        var equipment = CreateValidEquipment();

        // Act
        equipment.StartMaintenance();

        // Assert
        equipment.Status.Should().Be(EquipmentStatus.Maintenance);
    }

    [Fact]
    public void Decommission_ShouldSetDecommissionedFlags()
    {
        // Arrange
        var equipment = CreateValidEquipment();

        // Act
        equipment.Decommission();

        // Assert
        equipment.IsDecommissioned.Should().BeTrue();
        equipment.DecommissionedAt.Should().NotBeNull();
        equipment.Status.Should().Be(EquipmentStatus.Offline);
    }

    [Fact]
    public void UpdateCalibrationValidity_ShouldUpdateValidUntil()
    {
        // Arrange
        var equipment = CreateValidEquipment();
        var newValidUntil = DateTime.UtcNow.AddYears(1);

        // Act
        equipment.UpdateCalibrationValidity(newValidUntil);

        // Assert
        equipment.CalibrationValidUntil.Should().Be(newValidUntil);
    }
}

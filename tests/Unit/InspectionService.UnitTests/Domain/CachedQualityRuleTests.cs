using FluentAssertions;
using InspectionService.Api.Domain.Entities;
using Shared.Contracts.Enums;
using Xunit;

namespace InspectionService.UnitTests.Domain;

public class CachedQualityRuleTests
{
    [Theory]
    [InlineData("50", true)]   // Within range
    [InlineData("10", true)]   // At min boundary
    [InlineData("100", true)]  // At max boundary
    [InlineData("9.99", false)] // Below min
    [InlineData("100.01", false)] // Above max
    public void Evaluate_RangeRule_ShouldValidateCorrectly(string measuredValue, bool expected)
    {
        // Arrange
        var rule = new CachedQualityRule
        {
            Id = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            ParameterId = Guid.NewGuid(),
            ParameterName = "Temperature",
            RuleVersionId = Guid.NewGuid(),
            Version = 1,
            RuleType = RuleType.Range,
            MinValue = 10m,
            MaxValue = 100m
        };

        // Act
        var result = rule.Evaluate(measuredValue);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("50.00", true)]
    [InlineData("50", true)]
    [InlineData("50.01", false)]
    [InlineData("49.99", false)]
    public void Evaluate_ExactRule_ShouldValidateCorrectly(string measuredValue, bool expected)
    {
        // Arrange
        var rule = new CachedQualityRule
        {
            Id = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            ParameterId = Guid.NewGuid(),
            ParameterName = "Pressure",
            RuleVersionId = Guid.NewGuid(),
            Version = 1,
            RuleType = RuleType.Exact,
            ExpectedValue = 50m
        };

        // Act
        var result = rule.Evaluate(measuredValue);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("50", true)]   // Exactly at expected
    [InlineData("55", true)]   // At tolerance boundary
    [InlineData("45", true)]   // At tolerance boundary
    [InlineData("52.5", true)] // Within tolerance
    [InlineData("55.01", false)] // Just outside tolerance
    [InlineData("44.99", false)] // Just outside tolerance
    public void Evaluate_ToleranceRule_ShouldValidateCorrectly(string measuredValue, bool expected)
    {
        // Arrange
        var rule = new CachedQualityRule
        {
            Id = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            ParameterId = Guid.NewGuid(),
            ParameterName = "Weight",
            RuleVersionId = Guid.NewGuid(),
            Version = 1,
            RuleType = RuleType.Tolerance,
            ExpectedValue = 50m,
            Tolerance = 5m
        };

        // Act
        var result = rule.Evaluate(measuredValue);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("10", true)]   // At minimum
    [InlineData("100", true)]  // Above minimum
    [InlineData("9.99", false)] // Below minimum
    public void Evaluate_MinimumRule_ShouldValidateCorrectly(string measuredValue, bool expected)
    {
        // Arrange
        var rule = new CachedQualityRule
        {
            Id = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            ParameterId = Guid.NewGuid(),
            ParameterName = "Density",
            RuleVersionId = Guid.NewGuid(),
            Version = 1,
            RuleType = RuleType.Minimum,
            MinValue = 10m
        };

        // Act
        var result = rule.Evaluate(measuredValue);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("100", true)]  // At maximum
    [InlineData("50", true)]   // Below maximum
    [InlineData("100.01", false)] // Above maximum
    public void Evaluate_MaximumRule_ShouldValidateCorrectly(string measuredValue, bool expected)
    {
        // Arrange
        var rule = new CachedQualityRule
        {
            Id = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            ParameterId = Guid.NewGuid(),
            ParameterName = "Speed",
            RuleVersionId = Guid.NewGuid(),
            Version = 1,
            RuleType = RuleType.Maximum,
            MaxValue = 100m
        };

        // Act
        var result = rule.Evaluate(measuredValue);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("Red", true)]
    [InlineData("GREEN", true)]   // Case insensitive
    [InlineData("blue", true)]
    [InlineData("Yellow", false)] // Not in allowed list
    public void Evaluate_ExactWithAllowedValues_ShouldValidateCorrectly(string measuredValue, bool expected)
    {
        // Arrange
        var rule = new CachedQualityRule
        {
            Id = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            ParameterId = Guid.NewGuid(),
            ParameterName = "Color",
            RuleVersionId = Guid.NewGuid(),
            Version = 1,
            RuleType = RuleType.Exact,
            AllowedValues = ["Red", "Green", "Blue"]
        };

        // Act
        var result = rule.Evaluate(measuredValue);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Evaluate_NonNumericValue_WithoutAllowedValues_ShouldReturnFalse()
    {
        // Arrange
        var rule = new CachedQualityRule
        {
            Id = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            ParameterId = Guid.NewGuid(),
            ParameterName = "Test",
            RuleVersionId = Guid.NewGuid(),
            Version = 1,
            RuleType = RuleType.Range,
            MinValue = 0m,
            MaxValue = 100m
        };

        // Act
        var result = rule.Evaluate("not-a-number");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Evaluate_RangeRule_WithMissingBoundaries_ShouldReturnFalse()
    {
        // Arrange
        var rule = new CachedQualityRule
        {
            Id = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            ParameterId = Guid.NewGuid(),
            ParameterName = "Test",
            RuleVersionId = Guid.NewGuid(),
            Version = 1,
            RuleType = RuleType.Range,
            MinValue = null, // Missing
            MaxValue = 100m
        };

        // Act
        var result = rule.Evaluate("50");

        // Assert
        result.Should().BeFalse();
    }
}

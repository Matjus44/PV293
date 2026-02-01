using FluentAssertions;
using ProductService.Api.Domain.Entities;
using Shared.Contracts.Enums;
using Xunit;

namespace ProductService.UnitTests.Domain;

public class ProductParameterTests
{
    [Fact]
    public void Create_ShouldSucceed_WithValidInput()
    {
        // Act
        var result = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            "°C",
            DataType.Numeric
        );

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Temperature");
        result.Value.Unit.Should().Be("°C");
        result.Value.DataType.Should().Be(DataType.Numeric);
    }

    [Fact]
    public void Create_ShouldFail_WhenProductIdIsEmpty()
    {
        // Act
        var result = ProductParameter.Create(
            Guid.Empty,
            "Temperature",
            "°C",
            DataType.Numeric
        );

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Description.Should().Contain("ProductId");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_ShouldFail_WhenNameIsInvalid(string? name)
    {
        // Act
        var result = ProductParameter.Create(
            Guid.NewGuid(),
            name!,
            "°C",
            DataType.Numeric
        );

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Description.Should().Contain("name");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_ShouldFail_WhenUnitIsInvalid(string? unit)
    {
        // Act
        var result = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            unit!,
            DataType.Numeric
        );

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Description.Should().Contain("unit");
    }

    [Fact]
    public void CreateRule_ShouldCreateRule_WhenNoExistingRule()
    {
        // Arrange
        var param = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            "°C",
            DataType.Numeric
        ).Value;

        // Act
        var result = param.CreateRule(
            RuleType.Range,
            minValue: 10m,
            maxValue: 100m,
            expectedValue: null,
            tolerance: null,
            allowedValues: null
        );

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Version.Should().Be(1);
        result.Value.RuleType.Should().Be(RuleType.Range);
        param.CurrentRuleVersionId.Should().Be(result.Value.Id);
    }

    [Fact]
    public void UpdateRule_ShouldIncrementVersion_WhenRuleExists()
    {
        // Arrange
        var param = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            "°C",
            DataType.Numeric
        ).Value;

        param.CreateRule(RuleType.Range, 10m, 100m, null, null, null);

        // Act
        var result = param.UpdateRule(
            RuleType.Range,
            minValue: 20m,
            maxValue: 200m,
            expectedValue: null,
            tolerance: null,
            allowedValues: null
        );

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Version.Should().Be(2);
        param.RuleVersions.Should().HaveCount(2);
    }

    [Fact]
    public void CreateRule_ShouldFail_WhenRuleAlreadyExists()
    {
        // Arrange
        var param = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            "°C",
            DataType.Numeric
        ).Value;

        param.CreateRule(RuleType.Range, 10m, 100m, null, null, null);

        // Act
        var result = param.CreateRule(
            RuleType.Range,
            minValue: 20m,
            maxValue: 200m,
            expectedValue: null,
            tolerance: null,
            allowedValues: null
        );

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Description.Should().Contain("already exists");
    }

    [Fact]
    public void UpdateRule_ShouldFail_WhenNoRuleExists()
    {
        // Arrange
        var param = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            "°C",
            DataType.Numeric
        ).Value;

        // Act
        var result = param.UpdateRule(
            RuleType.Range,
            minValue: 20m,
            maxValue: 200m,
            expectedValue: null,
            tolerance: null,
            allowedValues: null
        );

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Description.Should().Contain("No quality rule exists");
    }

    [Theory]
    [InlineData(RuleType.Range, null, 100, null, null)]       // Missing MinValue
    [InlineData(RuleType.Range, 10, null, null, null)]        // Missing MaxValue
    [InlineData(RuleType.Exact, null, null, null, null)]      // Missing ExpectedValue
    [InlineData(RuleType.Minimum, null, null, null, null)]    // Missing MinValue
    [InlineData(RuleType.Maximum, null, null, null, null)]    // Missing MaxValue
    [InlineData(RuleType.Tolerance, null, null, 50, null)]    // Missing Tolerance
    [InlineData(RuleType.Tolerance, null, null, null, 5)]     // Missing ExpectedValue
    public void CreateRule_ShouldFail_WithInvalidRuleConfiguration(
        RuleType ruleType,
        int? minValue,
        int? maxValue,
        int? expectedValue,
        int? tolerance)
    {
        // Arrange
        var param = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            "°C",
            DataType.Numeric
        ).Value;

        // Act
        var result = param.CreateRule(
            ruleType,
            minValue: minValue.HasValue ? (decimal)minValue : null,
            maxValue: maxValue.HasValue ? (decimal)maxValue : null,
            expectedValue: expectedValue.HasValue ? (decimal)expectedValue : null,
            tolerance: tolerance.HasValue ? (decimal)tolerance : null,
            allowedValues: null
        );

        // Assert
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void CreateRule_ShouldFail_WhenMinGreaterThanMax()
    {
        // Arrange
        var param = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            "°C",
            DataType.Numeric
        ).Value;

        // Act
        var result = param.CreateRule(
            RuleType.Range,
            minValue: 100m,
            maxValue: 10m, // Min > Max
            expectedValue: null,
            tolerance: null,
            allowedValues: null
        );

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Description.Should().Contain("MinValue").And.Contain("MaxValue");
    }

    [Fact]
    public void CreateRule_ShouldFail_WhenToleranceIsNegative()
    {
        // Arrange
        var param = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            "°C",
            DataType.Numeric
        ).Value;

        // Act
        var result = param.CreateRule(
            RuleType.Tolerance,
            minValue: null,
            maxValue: null,
            expectedValue: 50m,
            tolerance: -5m, // Negative tolerance
            allowedValues: null
        );

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Description.Should().Contain("Tolerance");
    }

    [Fact]
    public void DeleteCurrentRule_ShouldRemoveCurrentRule()
    {
        // Arrange
        var param = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            "°C",
            DataType.Numeric
        ).Value;

        param.CreateRule(RuleType.Range, 10m, 100m, null, null, null);

        // Act
        var result = param.DeleteCurrentRule();

        // Assert
        result.IsSuccess.Should().BeTrue();
        param.CurrentRuleVersionId.Should().BeNull();
    }

    [Fact]
    public void DeleteCurrentRule_ShouldFail_WhenNoRuleExists()
    {
        // Arrange
        var param = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            "°C",
            DataType.Numeric
        ).Value;

        // Act
        var result = param.DeleteCurrentRule();

        // Assert
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void SoftDelete_ShouldPreventModifications()
    {
        // Arrange
        var param = ProductParameter.Create(
            Guid.NewGuid(),
            "Temperature",
            "°C",
            DataType.Numeric
        ).Value;

        param.SoftDelete();

        // Act
        var result = param.CreateRule(
            RuleType.Range,
            10m, 100m, null, null, null
        );

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Description.Should().Contain("deleted");
    }
}

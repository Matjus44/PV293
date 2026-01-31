using ProductService.Api.Domain.Abstractions;
using ProductService.Api.Domain.Common;
using ProductService.Api.Domain.Errors;
using Shared.Contracts.Enums;

namespace ProductService.Api.Domain.Entities;

public sealed class ProductParameter : IEntity
{
    private ProductParameter() { } // EF

    private ProductParameter(Guid productId, string name, string unit, DataType dataType)
    {
        Id = Guid.NewGuid();
        ProductId = productId;
        Name = name.Trim();
        Unit = unit.Trim();
        DataType = dataType;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static Result<ProductParameter> Create(Guid productId, string name, string unit, DataType dataType)
    {
        if (productId == Guid.Empty)
            return Result.Failure<ProductParameter>(ParameterErrors.ProductIdRequired);
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<ProductParameter>(ParameterErrors.NameRequired);
        if (string.IsNullOrWhiteSpace(unit))
            return Result.Failure<ProductParameter>(ParameterErrors.UnitRequired);

        return Result.Success(new ProductParameter(productId, name, unit, dataType));
    }

    public Guid Id { get; private set; }

    public Guid ProductId { get; private set; }

    public string Name { get; private set; } = null!;

    public string Unit { get; private set; } = null!;

    public DataType DataType { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? DeletedAtUtc { get; private set; }

    public Guid? CurrentRuleVersionId { get; private set; }

    private readonly List<QualityRuleVersion> _ruleVersions = new();
    public IReadOnlyCollection<QualityRuleVersion> RuleVersions => _ruleVersions.AsReadOnly();

    public void SoftDelete()
    {
        if (DeletedAtUtc is not null) return;

        var now = DateTime.UtcNow;
        DeletedAtUtc = now;
    }

    private Result EnsureNotDeleted()
    {
        if (DeletedAtUtc is not null)
            return Result.Failure(ParameterErrors.CannotModifyDeleted);
        return Result.Success();
    }

    public Result Update(string name, string unit, DataType dataType)
    {
        var deletedCheck = EnsureNotDeleted();
        if (deletedCheck.IsFailure)
            return deletedCheck;

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(ParameterErrors.NameRequired);
        if (string.IsNullOrWhiteSpace(unit))
            return Result.Failure(ParameterErrors.UnitRequired);

        Name = name.Trim();
        Unit = unit.Trim();
        DataType = dataType;
        
        return Result.Success();
    }

    public Result<QualityRuleVersion> CreateRule(
        RuleType ruleType,
        decimal? minValue,
        decimal? maxValue,
        decimal? expectedValue,
        decimal? tolerance,
        string[]? allowedValues)
    {
        var deletedCheck = EnsureNotDeleted();
        if (deletedCheck.IsFailure)
            return Result.Failure<QualityRuleVersion>(deletedCheck.Error);

        // Cannot create if a current rule already exists
        if (CurrentRuleVersionId is not null)
            return Result.Failure<QualityRuleVersion>(RuleErrors.RuleAlreadyExists);

        var validationResult = ValidateRule(ruleType, minValue, maxValue, expectedValue, tolerance, allowedValues);
        if (validationResult.IsFailure)
            return Result.Failure<QualityRuleVersion>(validationResult.Error);

        var now = DateTime.UtcNow;
        var nextVersion = (_ruleVersions.Count == 0) ? 1 : _ruleVersions.Max(v => v.Version) + 1;

        var newVersion = new QualityRuleVersion(
            parameterId: Id,
            version: nextVersion,
            ruleType: ruleType,
            minValue: minValue,
            maxValue: maxValue,
            expectedValue: expectedValue,
            tolerance: tolerance,
            allowedValues: allowedValues,
            validFromUtc: now
        );

        _ruleVersions.Add(newVersion);
        CurrentRuleVersionId = newVersion.Id;

        return Result.Success(newVersion);
    }

    public Result<QualityRuleVersion> UpdateRule(
        RuleType ruleType,
        decimal? minValue,
        decimal? maxValue,
        decimal? expectedValue,
        decimal? tolerance,
        string[]? allowedValues)
    {
        var deletedCheck = EnsureNotDeleted();
        if (deletedCheck.IsFailure)
            return Result.Failure<QualityRuleVersion>(deletedCheck.Error);

        // Cannot update if no current rule exists
        if (CurrentRuleVersionId is null)
            return Result.Failure<QualityRuleVersion>(RuleErrors.NoRuleExists);

        var validationResult = ValidateRule(ruleType, minValue, maxValue, expectedValue, tolerance, allowedValues);
        if (validationResult.IsFailure)
            return Result.Failure<QualityRuleVersion>(validationResult.Error);

        var now = DateTime.UtcNow;

        // Close the current rule
        var current = _ruleVersions.FirstOrDefault(v => v.Id == CurrentRuleVersionId);
        current?.Close(now);

        var nextVersion = _ruleVersions.Max(v => v.Version) + 1;

        var newVersion = new QualityRuleVersion(
            parameterId: Id,
            version: nextVersion,
            ruleType: ruleType,
            minValue: minValue,
            maxValue: maxValue,
            expectedValue: expectedValue,
            tolerance: tolerance,
            allowedValues: allowedValues,
            validFromUtc: now
        );

        _ruleVersions.Add(newVersion);
        CurrentRuleVersionId = newVersion.Id;

        return Result.Success(newVersion);
    }

    public Result<QualityRuleVersion> DeleteCurrentRule()
    {
        var deletedCheck = EnsureNotDeleted();
        if (deletedCheck.IsFailure)
            return Result.Failure<QualityRuleVersion>(deletedCheck.Error);

        // is there a current rule to delete?
        if (CurrentRuleVersionId is null)
            return Result.Failure<QualityRuleVersion>(RuleErrors.NoRuleExists);

        var current = _ruleVersions.FirstOrDefault(v => v.Id == CurrentRuleVersionId);
        if (current is null)
            return Result.Failure<QualityRuleVersion>(RuleErrors.VersionNotFound(CurrentRuleVersionId.Value));

        var now = DateTime.UtcNow;

        // soft-delete = close (set ValidTo)
        current.Close(now);

        // clear the current rule - no recalculation
        CurrentRuleVersionId = null;

        return Result.Success(current);
    }

    private static Result ValidateRule(
        RuleType ruleType,
        decimal? minValue,
        decimal? maxValue,
        decimal? expectedValue,
        decimal? tolerance,
        string[]? allowedValues)
    {
        _ = allowedValues;

        switch (ruleType)
        {
            case RuleType.Range:
                if (minValue is null || maxValue is null)
                    return Result.Failure(RuleErrors.RangeRequiresMinMax);
                if (minValue > maxValue)
                    return Result.Failure(RuleErrors.MinCannotBeGreaterThanMax);
                break;

            case RuleType.Exact:
                if (expectedValue is null)
                    return Result.Failure(RuleErrors.ExactRequiresExpectedValue);
                break;

            case RuleType.Minimum:
                if (minValue is null)
                    return Result.Failure(RuleErrors.MinimumRequiresMinValue);
                break;

            case RuleType.Maximum:
                if (maxValue is null)
                    return Result.Failure(RuleErrors.MaximumRequiresMaxValue);
                break;

            case RuleType.Tolerance:
                if (expectedValue is null || tolerance is null)
                    return Result.Failure(RuleErrors.ToleranceRequiresExpectedAndTolerance);
                if (tolerance < 0)
                    return Result.Failure(RuleErrors.ToleranceCannotBeNegative);
                break;

            default:
                return Result.Failure(RuleErrors.UnsupportedRuleType);
        }
        
        return Result.Success();
    }
}

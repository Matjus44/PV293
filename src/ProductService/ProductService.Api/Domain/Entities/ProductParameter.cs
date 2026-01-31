using ProductService.Api.Domain.Abstractions;
using ProductService.Api.Domain.Common;
using Shared.Contracts.Enums;

namespace ProductService.Api.Domain.Entities;

public class ProductParameter : IEntity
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
            return Result.Failure<ProductParameter>(Error.Validation("ProductId is required."));
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<ProductParameter>(Error.Validation("Parameter name is required."));
        if (string.IsNullOrWhiteSpace(unit))
            return Result.Failure<ProductParameter>(Error.Validation("Parameter unit is required."));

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
            return Result.Failure(Error.Validation("Cannot modify a deleted parameter."));
        return Result.Success();
    }

    public Result Update(string name, string unit, DataType dataType)
    {
        var deletedCheck = EnsureNotDeleted();
        if (deletedCheck.IsFailure)
            return deletedCheck;

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(Error.Validation("Parameter name is required."));
        if (string.IsNullOrWhiteSpace(unit))
            return Result.Failure(Error.Validation("Parameter unit is required."));

        Name = name.Trim();
        Unit = unit.Trim();
        DataType = dataType;
        
        return Result.Success();
    }

    public Result<QualityRuleVersion> CreateOrUpdateRule(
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

        var validationResult = ValidateRule(ruleType, minValue, maxValue, expectedValue, tolerance, allowedValues);
        if (validationResult.IsFailure)
            return Result.Failure<QualityRuleVersion>(validationResult.Error);

        var now = DateTime.UtcNow;

        if (CurrentRuleVersionId is Guid currentId)
        {
            var current = _ruleVersions.FirstOrDefault(v => v.Id == currentId);
            current?.Close(now);
        }

        var nextVersion = (_ruleVersions.Count == 0) ? 1 : _ruleVersions.Max(v => v.Version) + 1;

        var newVersion = new QualityRuleVersion(
            parameterId: Id,
            version: nextVersion,
            ruleType: ruleType,
            minValue: minValue,
            maxValue: maxValue,
            expectedValue: expectedValue,
            tolerance: tolerance,
            allowedValues: allowedValues, // currently unused by validation (no Enum in RuleType)
            validFromUtc: now
        );

        _ruleVersions.Add(newVersion);
        CurrentRuleVersionId = newVersion.Id;

        return Result.Success(newVersion);
    }

    public Result<QualityRuleVersion> DeleteRuleVersion(Guid? ruleVersionId = null)
    {
        var deletedCheck = EnsureNotDeleted();
        if (deletedCheck.IsFailure)
            return Result.Failure<QualityRuleVersion>(deletedCheck.Error);

        // is something to delete?
        if (ruleVersionId is null && CurrentRuleVersionId is null)
            return Result.Failure<QualityRuleVersion>(Error.NotFound("No quality rule exists for this parameter."));

        // choose target version
        var targetId = ruleVersionId ?? CurrentRuleVersionId!.Value;

        var target = _ruleVersions.FirstOrDefault(v => v.Id == targetId);
        if (target is null)
            return Result.Failure<QualityRuleVersion>(Error.NotFound($"Rule version '{targetId}' was not found."));

        var now = DateTime.UtcNow;

        // soft-delete = close
        target.Close(now);

        // if we deleted current -> compute new current
        if (CurrentRuleVersionId == target.Id)
        {
            var nextCurrent =
                _ruleVersions
                    .Where(v => v.Id != target.Id)
                    .OrderByDescending(v => v.Version)
                    .FirstOrDefault(v => v.ValidToUtc is null)
                ?? _ruleVersions
                    .Where(v => v.Id != target.Id)
                    .OrderByDescending(v => v.Version)
                    .FirstOrDefault();

            CurrentRuleVersionId = nextCurrent?.Id;
        }

        return Result.Success(target);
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
                    return Result.Failure(Error.Validation("Range rule requires MinValue and MaxValue."));
                if (minValue > maxValue)
                    return Result.Failure(Error.Validation("MinValue cannot be greater than MaxValue."));
                break;

            case RuleType.Exact:
                if (expectedValue is null)
                    return Result.Failure(Error.Validation("Exact rule requires ExpectedValue."));
                break;

            case RuleType.Minimum:
                if (minValue is null)
                    return Result.Failure(Error.Validation("Minimum rule requires MinValue."));
                break;

            case RuleType.Maximum:
                if (maxValue is null)
                    return Result.Failure(Error.Validation("Maximum rule requires MaxValue."));
                break;

            case RuleType.Tolerance:
                if (expectedValue is null || tolerance is null)
                    return Result.Failure(Error.Validation("Tolerance rule requires ExpectedValue and Tolerance."));
                if (tolerance < 0)
                    return Result.Failure(Error.Validation("Tolerance cannot be negative."));
                break;

            default:
                return Result.Failure(Error.Validation("Unsupported RuleType."));
        }
        
        return Result.Success();
    }
}

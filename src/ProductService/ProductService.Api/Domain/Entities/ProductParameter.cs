using ProductService.Api.Domain.Abstractions;
using ProductService.Api.Domain.Exceptions;
using Shared.Contracts.Enums;

namespace ProductService.Api.Domain.Entities;

public class ProductParameter : IEntity
{
    private ProductParameter() { } // EF

    internal ProductParameter(Guid productId, string name, string unit, DataType dataType)
    {
        if (productId == Guid.Empty)
            throw new DomainException("ProductId is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Parameter name is required.");
        if (string.IsNullOrWhiteSpace(unit))
            throw new DomainException("Parameter unit is required.");

        Id = Guid.NewGuid();
        ProductId = productId;
        Name = name.Trim();
        Unit = unit.Trim();
        DataType = dataType;
        CreatedAtUtc = DateTime.UtcNow;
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

    private void EnsureNotDeleted()
    {
        if (DeletedAtUtc is not null)
            throw new DomainException("Cannot modify a deleted parameter.");
    }

    public void Update(string name, string unit, DataType dataType)
    {
        EnsureNotDeleted();

        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Parameter name is required.");
        if (string.IsNullOrWhiteSpace(unit))
            throw new DomainException("Parameter unit is required.");

        Name = name.Trim();
        Unit = unit.Trim();
        DataType = dataType;
    }

    public QualityRuleVersion CreateOrUpdateRule(
        RuleType ruleType,
        decimal? minValue,
        decimal? maxValue,
        decimal? expectedValue,
        decimal? tolerance,
        string[]? allowedValues)
    {
        EnsureNotDeleted();

        ValidateRule(ruleType, minValue, maxValue, expectedValue, tolerance, allowedValues);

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

        return newVersion;
    }

    public QualityRuleVersion DeleteRuleVersion(Guid? ruleVersionId = null)
    {
        EnsureNotDeleted();

        // is something to delete?
        if (ruleVersionId is null && CurrentRuleVersionId is null)
            throw new NotFoundException("No quality rule exists for this parameter.");

        // choose target version
        var targetId = ruleVersionId ?? CurrentRuleVersionId!.Value;

        var target = _ruleVersions.FirstOrDefault(v => v.Id == targetId);
        if (target is null)
            throw new NotFoundException($"Rule version '{targetId}' was not found.");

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

        return target;
    }

    private static void ValidateRule(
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
                    throw new DomainException("Range rule requires MinValue and MaxValue.");
                if (minValue > maxValue)
                    throw new DomainException("MinValue cannot be greater than MaxValue.");
                break;

            case RuleType.Exact:
                if (expectedValue is null)
                    throw new DomainException("Exact rule requires ExpectedValue.");
                break;

            case RuleType.Minimum:
                if (minValue is null)
                    throw new DomainException("Minimum rule requires MinValue.");
                break;

            case RuleType.Maximum:
                if (maxValue is null)
                    throw new DomainException("Maximum rule requires MaxValue.");
                break;

            case RuleType.Tolerance:
                if (expectedValue is null || tolerance is null)
                    throw new DomainException("Tolerance rule requires ExpectedValue and Tolerance.");
                if (tolerance < 0)
                    throw new DomainException("Tolerance cannot be negative.");
                break;

            default:
                throw new DomainException("Unsupported RuleType.");
        }
    }
}

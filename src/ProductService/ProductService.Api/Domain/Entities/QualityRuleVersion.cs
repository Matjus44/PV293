using ProductService.Api.Domain.Abstractions;
using ProductService.Api.Domain.Exceptions;
using Shared.Contracts.Enums;

namespace ProductService.Api.Domain.Entities;

public class QualityRuleVersion : IEntity
{
    private QualityRuleVersion() { } // EF

    internal QualityRuleVersion(
        Guid parameterId,
        int version,
        RuleType ruleType,
        decimal? minValue,
        decimal? maxValue,
        decimal? expectedValue,
        decimal? tolerance,
        string[]? allowedValues,
        DateTime validFromUtc)
    {
        if (parameterId == Guid.Empty)
            throw new DomainException("ParameterId is required.");
        if (version <= 0)
            throw new DomainException("Version must be positive.");

        Id = Guid.NewGuid();
        ParameterId = parameterId;
        Version = version;

        RuleType = ruleType;
        MinValue = minValue;
        MaxValue = maxValue;
        ExpectedValue = expectedValue;
        Tolerance = tolerance;

        AllowedValues = allowedValues is null ? null : allowedValues.Select(x => x.Trim()).ToList();

        ValidFromUtc = validFromUtc;
    }

    public Guid Id { get; private set; }

    public Guid ParameterId { get; private set; }

    public int Version { get; private set; }

    public RuleType RuleType { get; private set; }

    public decimal? MinValue { get; private set; }
    public decimal? MaxValue { get; private set; }
    public decimal? ExpectedValue { get; private set; }
    public decimal? Tolerance { get; private set; }

    public List<string>? AllowedValues { get; private set; }

    public DateTime ValidFromUtc { get; private set; }

    public DateTime? ValidToUtc { get; private set; }

    internal void Close(DateTime closedAtUtc)
    {
        if (ValidToUtc is not null) return;

        if (closedAtUtc < ValidFromUtc)
            throw new DomainException("ValidTo cannot be earlier than ValidFrom.");

        ValidToUtc = closedAtUtc;
    }
}
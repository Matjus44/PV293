using System.Globalization;
using Shared.Contracts.Enums;

namespace InspectionService.Api.Domain.Entities;

public class CachedQualityRule
{
    public Guid Id { get; set; }

    public Guid ProductId { get; set; }

    public Guid ParameterId { get; set; }

    public string ParameterName { get; set; } = null!;

    public Guid RuleVersionId { get; set; }

    public int Version { get; set; }

    public RuleType RuleType { get; set; }

    public decimal? MinValue { get; set; }

    public decimal? MaxValue { get; set; }

    public decimal? ExpectedValue { get; set; }

    public decimal? Tolerance { get; set; }

    public string[]? AllowedValues { get; set; }

    public DateTime SyncedAt { get; set; } = DateTime.UtcNow;

    public bool Evaluate(string measuredValue)
    {
        if (!decimal.TryParse(measuredValue, NumberStyles.Number, CultureInfo.InvariantCulture, out var numericValue))
        {
            // For non-numeric, only AllowedValues rule type makes sense
            if (RuleType == RuleType.Exact && AllowedValues?.Length > 0)
            {
                return AllowedValues.Contains(measuredValue, StringComparer.OrdinalIgnoreCase);
            }

            return false;
        }

        return RuleType switch
        {
            RuleType.Range => MinValue.HasValue && MaxValue.HasValue
                                                && numericValue >= MinValue.Value && numericValue <= MaxValue.Value,
            RuleType.Exact => ExpectedValue.HasValue && numericValue == ExpectedValue.Value,
            RuleType.Minimum => MinValue.HasValue && numericValue >= MinValue.Value,
            RuleType.Maximum => MaxValue.HasValue && numericValue <= MaxValue.Value,
            RuleType.Tolerance => ExpectedValue.HasValue && Tolerance.HasValue
                                                         && Math.Abs(numericValue - ExpectedValue.Value) <=
                                                         Tolerance.Value,
            _ => false
        };
    }
}
using Shared.Contracts.Enums;

namespace ProductService.Api.Contracts.Dtos.Rules;

public sealed record UpdateQualityRuleRequest(
    RuleType RuleType,
    decimal? MinValue,
    decimal? MaxValue,
    decimal? ExpectedValue,
    decimal? Tolerance,
    string[]? AllowedValues
);
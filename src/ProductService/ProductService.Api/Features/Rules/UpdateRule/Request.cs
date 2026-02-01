using Shared.Contracts.Enums;

namespace ProductService.Api.Features.Rules.UpdateRule;

public sealed record UpdateRuleRequest(
    RuleType RuleType,
    decimal? MinValue,
    decimal? MaxValue,
    decimal? ExpectedValue,
    decimal? Tolerance,
    string[]? AllowedValues
);

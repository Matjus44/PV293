using Shared.Contracts.Enums;

namespace ProductService.Api.Features.Rules.CreateRule;

public sealed record CreateRuleRequest(
    RuleType RuleType,
    decimal? MinValue,
    decimal? MaxValue,
    decimal? ExpectedValue,
    decimal? Tolerance,
    string[]? AllowedValues
);

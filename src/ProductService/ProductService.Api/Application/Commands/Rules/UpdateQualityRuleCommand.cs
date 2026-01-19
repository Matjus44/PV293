using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Commands.Rules;

public sealed record UpdateQualityRuleCommand(
    Guid ProductId,
    Guid ParameterId,
    RuleType RuleType,
    decimal? MinValue,
    decimal? MaxValue,
    decimal? ExpectedValue,
    decimal? Tolerance,
    string[]? AllowedValues
);

public sealed record UpdateQualityRuleResult(
    Guid ProductId,
    Guid ParameterId,
    Guid RuleVersionId,
    int Version
);
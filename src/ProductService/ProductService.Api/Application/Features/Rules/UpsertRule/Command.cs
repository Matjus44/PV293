using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Features.Rules.UpsertRule;

public sealed record Command(
    Guid ProductId,
    Guid ParameterId,
    RuleType RuleType,
    decimal? MinValue,
    decimal? MaxValue,
    decimal? ExpectedValue,
    decimal? Tolerance,
    string[]? AllowedValues
);

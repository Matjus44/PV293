using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Features.Rules.GetCurrentRule;

public sealed record Response(
    Guid ProductId,
    Guid ParameterId,
    Guid RuleVersionId,
    int Version,
    RuleType RuleType,
    decimal? MinValue,
    decimal? MaxValue,
    decimal? ExpectedValue,
    decimal? Tolerance,
    IReadOnlyList<string>? AllowedValues,
    DateTime ValidFromUtc,
    DateTime? ValidToUtc
);
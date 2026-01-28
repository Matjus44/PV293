namespace ProductService.Api.Application.Features.Rules.GetRules;

using Shared.Contracts.Enums;

public sealed record RuleVersionDto(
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
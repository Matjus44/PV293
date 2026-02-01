using Shared.Contracts.Enums;

namespace ProductService.Api.Features.Common;

public sealed record RuleDto(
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

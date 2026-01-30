using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Dtos;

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
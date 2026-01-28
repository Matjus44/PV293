namespace ProductService.Api.Application.Features.Products.GetProductDetail;

using Shared.Contracts.Enums;

public sealed record ProductDetailRuleDto(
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
namespace ProductService.Api.Application.Features.Rules.GetRules;

using Shared.Contracts.Enums;

public sealed record Response(
    Guid ProductId,
    Guid ParameterId,
    Guid? CurrentRuleVersionId,
    IReadOnlyList<Response.Item> Versions
)
{
    public sealed record Item(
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
}
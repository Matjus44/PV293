using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Features.Products.GetProductDetail;

public sealed record Response(
    Guid Id,
    string Name,
    string Code,
    string? Description,
    IReadOnlyList<Response.ParameterItem> Parameters
)
{
    public sealed record ParameterItem(
        Guid ParameterId,
        string Name,
        string Unit,
        DataType DataType,
        Guid? CurrentRuleVersionId,
        IReadOnlyList<Response.RuleItem> Rules
    );

    public sealed record RuleItem(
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
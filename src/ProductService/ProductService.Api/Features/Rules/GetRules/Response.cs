using ProductService.Api.Features.Common;

namespace ProductService.Api.Features.Rules.GetRules;

public sealed record Response(
    Guid ProductId,
    Guid ParameterId,
    Guid? CurrentRuleVersionId,
    IReadOnlyList<RuleDto> Versions
);
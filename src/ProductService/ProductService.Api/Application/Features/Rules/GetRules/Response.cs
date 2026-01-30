using ProductService.Api.Application.Dtos;

namespace ProductService.Api.Application.Features.Rules.GetRules;

public sealed record Response(
    Guid ProductId,
    Guid ParameterId,
    Guid? CurrentRuleVersionId,
    IReadOnlyList<RuleDto> Versions
);
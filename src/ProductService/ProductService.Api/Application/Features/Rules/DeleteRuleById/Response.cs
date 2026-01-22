namespace ProductService.Api.Application.Features.Rules.DeleteRuleById;

public sealed record Response(
    Guid ProductId,
    Guid ParameterId,
    Guid RuleVersionId,
    int Version
);
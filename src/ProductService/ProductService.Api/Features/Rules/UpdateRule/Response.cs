namespace ProductService.Api.Features.Rules.UpdateRule;

public sealed record Response(
    Guid ProductId,
    Guid ParameterId,
    Guid RuleVersionId,
    int Version
);

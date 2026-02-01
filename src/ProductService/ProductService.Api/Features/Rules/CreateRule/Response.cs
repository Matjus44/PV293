namespace ProductService.Api.Features.Rules.CreateRule;

public sealed record Response(
    Guid ProductId,
    Guid ParameterId,
    Guid RuleVersionId,
    int Version
);

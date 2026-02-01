namespace ProductService.Api.Features.Rules.DeleteCurrentRule;

public sealed record Response(
    Guid ProductId,
    Guid ParameterId,
    Guid DeletedRuleVersionId,
    int DeletedVersion,
    Guid? NewCurrentRuleVersionId
);
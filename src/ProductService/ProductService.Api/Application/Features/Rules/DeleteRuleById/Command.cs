namespace ProductService.Api.Application.Features.Rules.DeleteRuleById;

public sealed record Command(
    Guid ProductId,
    Guid ParameterId,
    Guid RuleVersionId
);
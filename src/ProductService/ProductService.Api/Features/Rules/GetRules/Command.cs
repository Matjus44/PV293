namespace ProductService.Api.Features.Rules.GetRules;

public sealed record Command(Guid ProductId, Guid ParameterId);
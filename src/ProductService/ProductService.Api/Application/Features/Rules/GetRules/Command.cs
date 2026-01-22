namespace ProductService.Api.Application.Features.Rules.GetRules;

public sealed record Command(Guid ProductId, Guid ParameterId);
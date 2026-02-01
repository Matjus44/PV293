namespace ProductService.Api.Features.Rules.GetCurrentRule;

public sealed record Command(Guid ProductId, Guid ParameterId);
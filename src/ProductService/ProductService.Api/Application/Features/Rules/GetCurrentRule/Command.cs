namespace ProductService.Api.Application.Features.Rules.GetCurrentRule;

public sealed record Command(Guid ProductId, Guid ParameterId);
namespace ProductService.Api.Application.Features.Rules.DeleteCurrentRule;

public sealed record Command(Guid ProductId, Guid ParameterId);
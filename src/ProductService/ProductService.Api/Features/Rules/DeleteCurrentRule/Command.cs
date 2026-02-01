namespace ProductService.Api.Features.Rules.DeleteCurrentRule;

public sealed record Command(Guid ProductId, Guid ParameterId);
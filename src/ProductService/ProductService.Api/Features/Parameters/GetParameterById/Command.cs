namespace ProductService.Api.Features.Parameters.GetParameterById;

public sealed record Command(Guid ProductId, Guid ParameterId);
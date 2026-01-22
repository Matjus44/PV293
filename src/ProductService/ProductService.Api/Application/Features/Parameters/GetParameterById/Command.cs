namespace ProductService.Api.Application.Features.Parameters.GetParameterById;

public sealed record Command(Guid ProductId, Guid ParameterId);
namespace ProductService.Api.Application.Features.Parameters.DeleteParameter;

public sealed record Command(Guid ProductId, Guid ParameterId);
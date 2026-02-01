namespace ProductService.Api.Features.Parameters.DeleteParameter;

public sealed record Command(Guid ProductId, Guid ParameterId);
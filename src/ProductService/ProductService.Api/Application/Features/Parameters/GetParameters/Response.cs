using ProductService.Api.Application.Dtos;

namespace ProductService.Api.Application.Features.Parameters.GetParameters;

public sealed record Response(IReadOnlyList<ParameterDto> Items);
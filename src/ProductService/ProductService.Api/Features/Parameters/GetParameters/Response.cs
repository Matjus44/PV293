using ProductService.Api.Features.Common;

namespace ProductService.Api.Features.Parameters.GetParameters;

public sealed record Response(IReadOnlyList<ParameterDto> Items);
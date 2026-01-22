using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Features.Parameters.GetParameterById;

public sealed record Response(
    Guid ParameterId,
    string Name,
    string Unit,
    DataType DataType
);
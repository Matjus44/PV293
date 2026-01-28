namespace ProductService.Api.Application.Features.Parameters.GetParameters;

using Shared.Contracts.Enums;

public sealed record ParameterDto(
    Guid ParameterId,
    string Name,
    string? Unit,
    DataType DataType
);
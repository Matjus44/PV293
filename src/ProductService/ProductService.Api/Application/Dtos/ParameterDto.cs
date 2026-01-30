using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Dtos;

public record ParameterDto(
    Guid ParameterId,
    Guid ProductId,
    string Name,
    string Unit,
    DataType DataType
    );
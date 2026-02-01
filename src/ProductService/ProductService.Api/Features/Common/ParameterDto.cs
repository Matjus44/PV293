using Shared.Contracts.Enums;

namespace ProductService.Api.Features.Common;

public record ParameterDto(
    Guid ParameterId,
    Guid ProductId,
    string Name,
    string Unit,
    DataType DataType
);

using Shared.Contracts.Enums;

namespace ProductService.Api.Contracts.Dtos.Parameters;

public sealed record AddParameterRequest(
    string Name,
    string Unit,
    DataType DataType
);
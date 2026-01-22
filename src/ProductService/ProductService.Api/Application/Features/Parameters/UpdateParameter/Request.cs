using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Features.Parameters.UpdateParameter;

public sealed record Request(
    string Name,
    string Unit,
    DataType DataType
);
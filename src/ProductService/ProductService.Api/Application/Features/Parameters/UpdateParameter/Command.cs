using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Features.Parameters.UpdateParameter;

public sealed record Command(
    Guid ProductId,
    Guid ParameterId,
    string Name,
    string Unit,
    DataType DataType
);
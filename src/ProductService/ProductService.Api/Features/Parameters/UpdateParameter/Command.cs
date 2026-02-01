using Shared.Contracts.Enums;

namespace ProductService.Api.Features.Parameters.UpdateParameter;

public sealed record Command(
    Guid ProductId,
    Guid ParameterId,
    string Name,
    string Unit,
    DataType DataType
);
namespace ProductService.Api.Application.Features.Parameters.AddParameter;
using Shared.Contracts.Enums;

public sealed record Command(
    Guid ProductId,
    string Name,
    string Unit,
    DataType DataType
);
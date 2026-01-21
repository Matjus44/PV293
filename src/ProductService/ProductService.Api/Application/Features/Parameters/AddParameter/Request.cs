namespace ProductService.Api.Application.Features.Parameters.AddParameter;
using Shared.Contracts.Enums;

public sealed record Request(
    string Name,
    string Unit,
    DataType DataType
);
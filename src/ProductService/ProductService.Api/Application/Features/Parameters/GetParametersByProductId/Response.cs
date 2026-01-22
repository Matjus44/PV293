namespace ProductService.Api.Application.Features.Parameters.GetParametersByProductId;
using Shared.Contracts.Enums;

public sealed record Response(IReadOnlyList<Response.Item> Items)
{
    public sealed record Item(
        Guid ParameterId,
        string Name,
        string? Unit,
        DataType DataType
    );
}
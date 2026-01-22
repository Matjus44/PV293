namespace ProductService.Api.Application.Features.Products.GetProducts;

public sealed record Response(IReadOnlyList<Response.Item> Items)
{
    public sealed record Item(
        Guid Id,
        string Name,
        string Code,
        string? Description
    );
}
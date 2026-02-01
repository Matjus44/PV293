namespace ProductService.Api.Features.Products.UpdateProduct;

public sealed record Command(
    Guid ProductId,
    string Name,
    string Code,
    string? Description
);
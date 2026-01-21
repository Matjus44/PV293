namespace ProductService.Api.Application.Features.Products.UpdateProduct;

public sealed record Command(
    Guid ProductId,
    string Name,
    string Code,
    string? Description
);
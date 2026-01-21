namespace ProductService.Api.Application.Features.Products.UpdateProduct;

public sealed record Request(
    string Name,
    string Code,
    string? Description
);

namespace ProductService.Api.Application.Features.Products.CreateProduct;

public sealed record Request(
    string Name,
    string Code,
    string? Description
);
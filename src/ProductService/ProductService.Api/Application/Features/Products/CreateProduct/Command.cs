namespace ProductService.Api.Application.Features.Products.CreateProduct;

public sealed record Command(
    string Name,
    string Code,
    string? Description
);
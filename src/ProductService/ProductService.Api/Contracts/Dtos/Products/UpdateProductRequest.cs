namespace ProductService.Api.Contracts.Dtos.Products;

public sealed record UpdateProductRequest(
    string Name,
    string Code,
    string? Description
);
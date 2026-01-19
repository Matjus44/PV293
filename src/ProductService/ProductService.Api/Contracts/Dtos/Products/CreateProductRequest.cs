namespace ProductService.Api.Contracts.Dtos.Products;

public sealed record CreateProductRequest(
    string Name,
    string Code,
    string? Description
);
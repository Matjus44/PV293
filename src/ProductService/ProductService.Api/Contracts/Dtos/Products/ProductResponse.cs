namespace ProductService.Api.Contracts.Dtos.Products;

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string Code,
    string? Description
);
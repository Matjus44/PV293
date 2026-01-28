namespace ProductService.Api.Application.Features.Products.GetProducts;

public sealed record ProductListItemDto(
    Guid Id,
    string Name,
    string Code,
    string? Description
);
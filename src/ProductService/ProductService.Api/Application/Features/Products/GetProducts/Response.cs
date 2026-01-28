namespace ProductService.Api.Application.Features.Products.GetProducts;

public sealed record Response(IReadOnlyList<ProductListItemDto> Items);
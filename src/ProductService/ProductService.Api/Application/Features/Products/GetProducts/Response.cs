using ProductService.Api.Application.Dtos;

namespace ProductService.Api.Application.Features.Products.GetProducts;

public sealed record Response(IReadOnlyList<ProductDto> Items);
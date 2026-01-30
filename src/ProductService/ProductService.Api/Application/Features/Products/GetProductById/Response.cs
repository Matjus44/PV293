using ProductService.Api.Application.Dtos;

namespace ProductService.Api.Application.Features.Products.GetProductById;

public sealed record Response(ProductDto Product);
using ProductService.Api.Features.Common;

namespace ProductService.Api.Features.Products.GetProducts;

public sealed record Response(IReadOnlyList<ProductDto> Items);
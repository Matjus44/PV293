using ProductService.Api.Features.Common;

namespace ProductService.Api.Features.Products.GetProductById;

public sealed record Response(ProductDto Product);
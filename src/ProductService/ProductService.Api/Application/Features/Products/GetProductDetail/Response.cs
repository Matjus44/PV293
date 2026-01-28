namespace ProductService.Api.Application.Features.Products.GetProductDetail;

public sealed record Response(
    Guid Id,
    string Name,
    string Code,
    string? Description,
    IReadOnlyList<ProductDetailParameterDto> Parameters
);
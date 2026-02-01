namespace ProductService.Api.Features.Products.UpdateProduct;

public sealed record UpdateProductRequest(string Name, string Code, string? Description);

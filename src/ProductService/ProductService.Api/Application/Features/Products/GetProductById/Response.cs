namespace ProductService.Api.Application.Features.Products.GetProductById;

public sealed record Response(
    Guid Id,
    string Name,
    string Code,
    string? Description
);
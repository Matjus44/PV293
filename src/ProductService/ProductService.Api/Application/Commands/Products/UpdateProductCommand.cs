namespace ProductService.Api.Application.Commands.Products;

public sealed record UpdateProductCommand(
    Guid ProductId,
    string Name,
    string Code,
    string? Description
);

public sealed record UpdateProductResult(Guid ProductId);
namespace ProductService.Api.Application.Commands.Products;

public sealed record CreateProductCommand(
    string Name,
    string Code,
    string? Description
);

public sealed record CreateProductResult(Guid ProductId);
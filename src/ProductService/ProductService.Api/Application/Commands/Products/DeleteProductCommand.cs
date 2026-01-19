namespace ProductService.Api.Application.Commands.Products;

public sealed record DeleteProductCommand(Guid ProductId);

public sealed record DeleteProductResult(Guid ProductId);
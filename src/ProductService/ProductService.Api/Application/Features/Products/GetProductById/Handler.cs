using ProductService.Api.Application.Abstractions;

namespace ProductService.Api.Application.Features.Products.GetProductById;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Response?> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.Id, includeChildren: false, ct);
        return product is null ? null : new Response(product.Id, product.Name, product.Code, product.Description);
    }
}
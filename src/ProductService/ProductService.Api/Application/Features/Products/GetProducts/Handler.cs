using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Dtos;

namespace ProductService.Api.Application.Features.Products.GetProducts;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Response> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var products = await _repo.ListAsync(ct);

        var items = products
            .Select(p => new ProductDto(p.Id, p.Name, p.Code, p.Description))
            .ToList();

        return new Response(items);
    }
}
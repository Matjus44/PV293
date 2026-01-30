using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Dtos;
using ProductService.Api.Domain.Exceptions;

namespace ProductService.Api.Application.Features.Parameters.GetParameters;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Response> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct)
                      ?? throw new NotFoundException($"Product '{cmd.ProductId}' not found.");

        var items = product.Parameters
            .Select(p => new ParameterDto(
                ParameterId: p.Id,
                ProductId: product.Id,
                Name: p.Name,
                Unit: p.Unit,
                DataType: p.DataType
            ))
            .ToList();

        return new Response(items);
    }
}
using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Dtos;
using ProductService.Api.Application.Errors;
using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Features.Parameters.GetParameters;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Result<Response>> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct);
        
        if (product is null)
            return Result.Failure<Response>(ProductErrors.NotFound(cmd.ProductId));

        var items = product.Parameters
            .Select(p => new ParameterDto(
                ParameterId: p.Id,
                ProductId: product.Id,
                Name: p.Name,
                Unit: p.Unit,
                DataType: p.DataType
            ))
            .ToList();

        return Result.Success(new Response(items));
    }
}
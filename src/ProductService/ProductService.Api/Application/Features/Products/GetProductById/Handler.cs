using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Common;
using ProductService.Api.Application.Dtos;
using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Features.Products.GetProductById;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Result<Response>> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.Id, includeChildren: false, ct);
        
        if (product is null)
            return Result.Failure<Response>(ProductErrors.NotFound(cmd.Id));
        
        return Result.Success(new Response(
            new ProductDto(
                Id: product.Id,
                Name: product.Name,
                Code: product.Code,
                Description: product.Description
            )
        ));
    }
}
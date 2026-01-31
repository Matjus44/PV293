using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Dtos;
using ProductService.Api.Application.Errors;
using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Features.Parameters.GetParameterById;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Result<Response>> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct);
        
        if (product is null)
            return Result.Failure<Response>(ProductErrors.NotFound(cmd.ProductId));

        var parameter = product.Parameters.FirstOrDefault(p => p.Id == cmd.ParameterId && p.DeletedAtUtc is null);
        
        if (parameter is null)
            return Result.Failure<Response>(ParameterErrors.NotFoundInProduct(cmd.ProductId, cmd.ParameterId));

        return Result.Success(new Response(
            new ParameterDto(
                ParameterId: parameter.Id,
                ProductId: product.Id,
                Name: parameter.Name,
                Unit: parameter.Unit,
                DataType: parameter.DataType
            )
        ));
    }
}
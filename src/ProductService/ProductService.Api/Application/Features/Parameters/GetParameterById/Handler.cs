using ProductService.Api.Application.Abstractions;
using ProductService.Api.Domain.Exceptions;

namespace ProductService.Api.Application.Features.Parameters.GetParameterById;

public sealed class Handler
{
    private readonly IProductRepository _repo;

    public Handler(IProductRepository repo) => _repo = repo;

    public async Task<Response> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct)
                      ?? throw new NotFoundException($"Product '{cmd.ProductId}' not found.");

        var parameter = product.GetParameterOrThrow(cmd.ParameterId);

        return new Response(
            parameter.Id,
            parameter.Name,
            parameter.Unit,
            parameter.DataType
        );
    }
}
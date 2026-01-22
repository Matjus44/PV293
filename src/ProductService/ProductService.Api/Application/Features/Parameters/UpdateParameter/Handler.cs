using ProductService.Api.Application.Abstractions;
using ProductService.Api.Domain.Exceptions;

namespace ProductService.Api.Application.Features.Parameters.UpdateParameter;

public sealed class Handler
{
    private readonly IProductRepository _repo;
    private readonly IUnitOfWork _uow;

    public Handler(IProductRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task<Response> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct)
                      ?? throw new NotFoundException($"Product '{cmd.ProductId}' not found.");

        var parameter = product.GetParameterOrThrow(cmd.ParameterId);

        parameter.Update(cmd.Name, cmd.Unit, cmd.DataType);

        await _uow.SaveChangesAsync(ct);

        return new Response(product.Id, parameter.Id);
    }
}
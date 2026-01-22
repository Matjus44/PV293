using ProductService.Api.Application.Abstractions;
using ProductService.Api.Domain.Exceptions;

namespace ProductService.Api.Application.Features.Parameters.DeleteParameter;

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

        product.RemoveParameter(cmd.ParameterId);

        await _uow.SaveChangesAsync(ct);

        return new Response(product.Id, cmd.ParameterId);
    }
}
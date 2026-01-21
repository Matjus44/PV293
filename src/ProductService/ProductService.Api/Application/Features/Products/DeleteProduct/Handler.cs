using ProductService.Api.Application.Abstractions;
using ProductService.Api.Domain.Exceptions;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Features.Products.DeleteProduct;

public class Handler
{
    private readonly IProductRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IEventBus _eventBus;

    public Handler(IProductRepository repo, IUnitOfWork uow, IEventBus eventBus)
    {
        _repo = repo;
        _uow = uow;
        _eventBus = eventBus;
    }

    public async Task<Response> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: false, ct)
                      ?? throw new NotFoundException($"Product '{cmd.ProductId}' not found.");

        product.SoftDelete();

        await _uow.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(new ProductDeleted
        {
            ProductId = product.Id
        }, ct);

        return new Response(product.Id);
    }
}
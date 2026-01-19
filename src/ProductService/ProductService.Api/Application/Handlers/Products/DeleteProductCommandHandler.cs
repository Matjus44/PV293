using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Commands.Products;
using ProductService.Api.Domain.Exceptions;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Handlers.Products;

public sealed class DeleteProductCommandHandler
{
    private readonly IProductRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IEventBus _eventBus;

    public DeleteProductCommandHandler(IProductRepository repo, IUnitOfWork uow, IEventBus eventBus)
    {
        _repo = repo;
        _uow = uow;
        _eventBus = eventBus;
    }

    public async Task<DeleteProductResult> HandleAsync(DeleteProductCommand cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: false, ct)
                      ?? throw new NotFoundException($"Product '{cmd.ProductId}' not found.");

        product.SoftDelete();

        await _uow.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(new ProductDeleted
        {
            ProductId = product.Id
        }, ct);

        return new DeleteProductResult(product.Id);
    }
}
using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Commands.Products;
using ProductService.Api.Domain.Exceptions;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Handlers.Products;

public sealed class UpdateProductCommandHandler
{
    private readonly IProductRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IEventBus _eventBus;

    public UpdateProductCommandHandler(IProductRepository repo, IUnitOfWork uow, IEventBus eventBus)
    {
        _repo = repo;
        _uow = uow;
        _eventBus = eventBus;
    }

    public async Task<UpdateProductResult> HandleAsync(UpdateProductCommand cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: false, ct)
                      ?? throw new NotFoundException($"Product '{cmd.ProductId}' not found.");

        if (await _repo.CodeExistsAsync(cmd.Code, excludeProductId: cmd.ProductId, ct))
            throw new DomainException($"Product with code '{cmd.Code}' already exists.");

        product.Update(cmd.Name, cmd.Code, cmd.Description);

        await _uow.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(new ProductUpdated
        {
            ProductId = product.Id,
            Name = product.Name,
            Code = product.Code,
            Description = product.Description
        }, ct);

        return new UpdateProductResult(product.Id);
    }
}
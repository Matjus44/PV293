using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Commands.Products;
using ProductService.Api.Domain.Entities;
using ProductService.Api.Domain.Exceptions;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Handlers.Products;

public sealed class CreateProductCommandHandler
{
    private readonly IProductRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IEventBus _eventBus;

    public CreateProductCommandHandler(IProductRepository repo, IUnitOfWork uow, IEventBus eventBus)
    {
        _repo = repo;
        _uow = uow;
        _eventBus = eventBus;
    }

    public async Task<CreateProductResult> HandleAsync(CreateProductCommand cmd, CancellationToken ct = default)
    {
        if (await _repo.CodeExistsAsync(cmd.Code, excludeProductId: null, ct))
            throw new DomainException($"Product with code '{cmd.Code}' already exists.");

        var product = new Product(cmd.Name, cmd.Code, cmd.Description);

        _repo.Add(product);
        await _uow.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(new ProductCreated
        {
            ProductId = product.Id,
            Name = product.Name,
            Code = product.Code,
            Description = product.Description
        }, ct);

        return new CreateProductResult(product.Id);
    }
}
using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Errors;
using ProductService.Api.Domain.Common;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Features.Products.DeleteProduct;

public sealed class Handler
{
    private readonly IProductRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IEventBus _eventBus;
    private readonly ILogger<Handler> _logger;

    public Handler(IProductRepository repo, IUnitOfWork uow, IEventBus eventBus, ILogger<Handler> logger)
    {
        _repo = repo;
        _uow = uow;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<Result> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        _logger.LogInformation("Deleting product {ProductId}", cmd.ProductId);
        
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: false, ct);
        
        if (product is null)
        {
            _logger.LogWarning("Product {ProductId} not found", cmd.ProductId);
            return Result.Failure(ProductErrors.NotFound(cmd.ProductId));
        }

        product.SoftDelete();

        await _uow.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(new ProductDeleted
        {
            ProductId = product.Id
        }, ct);


        _logger.LogInformation("Successfully deleted product {ProductId}", product.Id);

        return Result.Success();
    }
}
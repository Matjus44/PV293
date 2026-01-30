using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Common;
using ProductService.Api.Domain.Common;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Features.Products.UpdateProduct;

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

    public async Task<Result<Response>> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Updating product {ProductId}", cmd.ProductId);
        
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: false, ct);
        
        if (product is null)
        {
            _logger.LogWarning("Product {ProductId} not found", cmd.ProductId);
            return Result.Failure<Response>(ProductErrors.NotFound(cmd.ProductId));
        }

        if (await _repo.CodeExistsAsync(cmd.Code, excludeProductId: cmd.ProductId, ct))
        {
            _logger.LogWarning("Product with code {Code} already exists", cmd.Code);
            return Result.Failure<Response>(ProductErrors.CodeAlreadyExists(cmd.Code));
        }

        var updateResult = product.Update(cmd.Name, cmd.Code, cmd.Description);
        if (updateResult.IsFailure)
            return Result.Failure<Response>(updateResult.Error);

        await _uow.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(new ProductUpdated
        {
            ProductId = product.Id,
            Name = product.Name,
            Code = product.Code,
            Description = product.Description
        }, ct);

        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Successfully updated product {ProductId}", product.Id);

        return Result.Success(new Response(product.Id));
    }
}
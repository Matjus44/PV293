using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Errors;
using ProductService.Api.Domain.Common;
using ProductService.Api.Domain.Entities;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Features.Products.CreateProduct;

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
            _logger.LogInformation("Creating product with code {Code}", cmd.Code);
        
        if (await _repo.CodeExistsAsync(cmd.Code, excludeProductId: null, ct))
        {
            _logger.LogWarning("Product with code {Code} already exists", cmd.Code);
            return Result.Failure<Response>(ProductErrors.CodeAlreadyExists(cmd.Code));
        }

        var productResult = Product.Create(cmd.Name, cmd.Code, cmd.Description);
        if (productResult.IsFailure)
            return Result.Failure<Response>(productResult.Error);

        var product = productResult.Value;

        _repo.Add(product);
        await _uow.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(new ProductCreated
        {
            ProductId = product.Id,
            Name = product.Name,
            Code = product.Code,
            Description = product.Description
        }, ct);

        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Successfully created product {ProductId} with code {Code}", product.Id, product.Code);

        return Result.Success(new Response(product.Id));
    }
}
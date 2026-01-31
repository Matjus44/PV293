using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Common;
using ProductService.Api.Domain.Common;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Features.Parameters.AddParameter;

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
            _logger.LogInformation("Adding parameter {ParameterName} to product {ProductId}", cmd.Name, cmd.ProductId);
        
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct);
        
        if (product is null)
        {
            _logger.LogWarning("Product {ProductId} not found", cmd.ProductId);
            return Result.Failure<Response>(ProductErrors.NotFound(cmd.ProductId));
        }

        var parameterResult = product.AddParameter(
            name: cmd.Name,
            unit: cmd.Unit,
            dataType: cmd.DataType
        );

        if (parameterResult.IsFailure)
            return Result.Failure<Response>(parameterResult.Error);

        var parameter = parameterResult.Value;

        await _uow.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(new ParameterAdded
        {
            ProductId = product.Id,
            ParameterId = parameter.Id,
            Name = parameter.Name,
            Unit = parameter.Unit,
            DataType = parameter.DataType
        }, ct);

        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Successfully added parameter {ParameterId} to product {ProductId}", parameter.Id, product.Id);

        return Result.Success(new Response(product.Id, parameter.Id));
    }
}
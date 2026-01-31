using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Errors;
using ProductService.Api.Domain.Common;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Features.Rules.DeleteRuleById;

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
        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Deleting rule {RuleVersionId} from parameter {ParameterId} in product {ProductId}",
                cmd.RuleVersionId, cmd.ParameterId, cmd.ProductId);
        
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct);
        
        if (product is null)
        {
            _logger.LogWarning("Product {ProductId} not found", cmd.ProductId);
            return Result.Failure(ProductErrors.NotFound(cmd.ProductId));
        }

        var parameterResult = product.GetParameter(cmd.ParameterId);
        
        if (parameterResult.IsFailure)
        {
            _logger.LogWarning("Parameter {ParameterId} not found in product {ProductId}", cmd.ParameterId, cmd.ProductId);
            return Result.Failure(ParameterErrors.NotFoundInProduct(cmd.ProductId, cmd.ParameterId));
        }
        
        var parameter = parameterResult.Value;
        var deleteResult = parameter.DeleteRuleVersion(cmd.RuleVersionId);

        if (deleteResult.IsFailure)
            return Result.Failure(deleteResult.Error);

        var deleted = deleteResult.Value;

        await _uow.SaveChangesAsync(ct);
        
        await _eventBus.PublishAsync(new QualityRuleDeleted
        {
            ProductId = product.Id,
            ParameterId = parameter.Id,
            DeletedRuleVersionId = deleted.Id,
            DeletedVersion = deleted.Version,
            NewCurrentRuleVersionId = parameter.CurrentRuleVersionId
        }, ct);

        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Successfully deleted rule {RuleVersionId} (version {Version}) from parameter {ParameterId}",
                deleted.Id, deleted.Version, parameter.Id);

        return Result.Success();
    }
}
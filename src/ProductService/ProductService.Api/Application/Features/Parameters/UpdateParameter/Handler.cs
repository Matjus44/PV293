using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Common;
using ProductService.Api.Domain.Common;

namespace ProductService.Api.Application.Features.Parameters.UpdateParameter;

public sealed class Handler
{
    private readonly IProductRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<Handler> _logger;

    public Handler(IProductRepository repo, IUnitOfWork uow, ILogger<Handler> logger)
    {
        _repo = repo;
        _uow = uow;
        _logger = logger;
    }

    public async Task<Result<Response>> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Updating parameter {ParameterId} in product {ProductId}", cmd.ParameterId, cmd.ProductId);
        
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct);
        
        if (product is null)
        {
            _logger.LogWarning("Product {ProductId} not found", cmd.ProductId);
            return Result.Failure<Response>(ProductErrors.NotFound(cmd.ProductId));
        }

        var parameterResult = product.GetParameter(cmd.ParameterId);
        
        if (parameterResult.IsFailure)
        {
            _logger.LogWarning("Parameter {ParameterId} not found in product {ProductId}", cmd.ParameterId, cmd.ProductId);
            return Result.Failure<Response>(ParameterErrors.NotFoundInProduct(cmd.ProductId, cmd.ParameterId));
        }

        var parameter = parameterResult.Value;
        var updateResult = parameter.Update(cmd.Name, cmd.Unit, cmd.DataType);
        
        if (updateResult.IsFailure)
            return Result.Failure<Response>(updateResult.Error);

        await _uow.SaveChangesAsync(ct);

        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Successfully updated parameter {ParameterId}", parameter.Id);

        return Result.Success(new Response(product.Id, parameter.Id));
    }
}
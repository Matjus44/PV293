using ProductService.Api.Application.Abstractions;
using ProductService.Api.Application.Common;

namespace ProductService.Api.Application.Features.Parameters.DeleteParameter;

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

    public async Task<Result> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        _logger.LogInformation("Deleting parameter {ParameterId} from product {ProductId}", cmd.ParameterId, cmd.ProductId);
        
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct);
        
        if (product is null)
        {
            _logger.LogWarning("Product {ProductId} not found", cmd.ProductId);
            return Result.Failure(ProductErrors.NotFound(cmd.ProductId));
        }

        product.RemoveParameter(cmd.ParameterId);

        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Successfully deleted parameter {ParameterId} from product {ProductId}", cmd.ParameterId, cmd.ProductId);

        return Result.Success();
    }
}
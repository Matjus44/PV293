using ProductService.Api.Application.Abstractions;
using ProductService.Api.Domain.Exceptions;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Features.Rules.DeleteCurrentRule;

public sealed class Handler
{
    private readonly IProductRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IEventBus _eventBus;

    public Handler(IProductRepository repo, IUnitOfWork uow, IEventBus eventBus)
    {
        _repo = repo;
        _uow = uow;
        _eventBus = eventBus;
    }

    public async Task<Response> HandleAsync(Command cmd, CancellationToken ct = default)
    {
        var product = await _repo.GetByIdAsync(cmd.ProductId, includeChildren: true, ct)
                      ?? throw new NotFoundException($"Product '{cmd.ProductId}' not found.");

        var parameter = product.GetParameterOrThrow(cmd.ParameterId);
        
        var deleted = parameter.DeleteRuleVersion(ruleVersionId: null);

        await _uow.SaveChangesAsync(ct);
        
        await _eventBus.PublishAsync(new QualityRuleDeleted
        {
            ProductId = product.Id,
            ParameterId = parameter.Id,
            DeletedRuleVersionId = deleted.Id,
            DeletedVersion = deleted.Version,
            NewCurrentRuleVersionId = parameter.CurrentRuleVersionId
        }, ct);

        return new Response(
            product.Id,
            parameter.Id,
            deleted.Id,
            deleted.Version,
            parameter.CurrentRuleVersionId
        );
    }
}
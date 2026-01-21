using ProductService.Api.Application.Abstractions;
using ProductService.Api.Domain.Exceptions;
using Shared.Contracts.Events;

namespace ProductService.Api.Application.Features.Parameters.AddParameter;

public class Handler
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

        var parameter = product.AddParameter(
            name: cmd.Name,
            unit: cmd.Unit,
            dataType: cmd.DataType 
        );

        
        await _uow.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(new ParameterAdded
        {
            ProductId = product.Id,
            ParameterId = parameter.Id,
            Name = parameter.Name,
            Unit = parameter.Unit,
            DataType = parameter.DataType
        }, ct);

        return new Response(product.Id, parameter.Id);
    }
}
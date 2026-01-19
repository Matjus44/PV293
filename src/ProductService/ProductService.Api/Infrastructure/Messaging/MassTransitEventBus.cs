using MassTransit;
using ProductService.Api.Application.Abstractions;
using Shared.Contracts.Events;

namespace ProductService.Api.Infrastructure.Messaging;

public sealed class MassTransitEventBus : IEventBus
{
    private readonly IPublishEndpoint _publish;

    public MassTransitEventBus(IPublishEndpoint publish) => _publish = publish;

    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default)
        where TEvent : IEvent
        => _publish.Publish(@event, ct);
}
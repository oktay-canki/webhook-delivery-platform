namespace WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;

public interface IApplicationEventDispatcher
{
    Task DispatchAsync<TEvent>(
        TEvent @event,
        CancellationToken cancellationToken = default
    )
        where TEvent : IApplicationEvent;
}

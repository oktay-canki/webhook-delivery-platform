namespace WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;

public interface IApplicationEventHandler<in TEvent>
    where TEvent : IApplicationEvent
{
    Task HandleAsync(
        TEvent @event,
        CancellationToken cancellationToken
    );
}

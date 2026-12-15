using Microsoft.Extensions.DependencyInjection;

namespace WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;

public sealed class ApplicationEventDispatcher(
    IServiceProvider serviceProvider
) : IApplicationEventDispatcher
{
    /// <summary>
    /// Dispatches an application event to all registered handlers sequentially.
    /// </summary>
    /// <remarks>
    /// Dispatch stops when a handler throws an exception.
    /// The exception is propagated to the publisher, and subsequent handlers
    /// are not executed.
    /// </remarks>
    public async Task DispatchAsync<TEvent>(
        TEvent @event,
        CancellationToken cancellationToken = default
    )
        where TEvent : IApplicationEvent
    {
        ArgumentNullException.ThrowIfNull(@event);

        var handlers = serviceProvider
            .GetServices<IApplicationEventHandler<TEvent>>();

        foreach (var handler in handlers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await handler.HandleAsync(@event, cancellationToken);
        }
    }
}

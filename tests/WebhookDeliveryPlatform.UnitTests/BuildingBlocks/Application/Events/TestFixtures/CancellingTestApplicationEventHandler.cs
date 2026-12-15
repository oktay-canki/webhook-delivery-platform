using WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;

namespace WebhookDeliveryPlatform.UnitTests.BuildingBlocks.Application.Events.TestFixtures;

internal sealed class CancellingTestApplicationEventHandler(
    CancellationTokenSource cancellationTokenSource
) : IApplicationEventHandler<TestApplicationEvent>
{
    public Task HandleAsync(
        TestApplicationEvent @event,
        CancellationToken cancellationToken)
    {
        cancellationTokenSource.Cancel();

        return Task.CompletedTask;
    }
}

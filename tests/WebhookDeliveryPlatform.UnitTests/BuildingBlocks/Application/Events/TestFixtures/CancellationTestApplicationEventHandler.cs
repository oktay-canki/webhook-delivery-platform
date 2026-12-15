using WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;

namespace WebhookDeliveryPlatform.UnitTests.BuildingBlocks.Application.Events.TestFixtures;

internal sealed class CancellationTestApplicationEventHandler
    : IApplicationEventHandler<TestApplicationEvent>
{
    public CancellationToken ReceivedCancellationToken { get; private set; }

    public Task HandleAsync(
        TestApplicationEvent @event,
        CancellationToken cancellationToken)
    {
        ReceivedCancellationToken = cancellationToken;

        return Task.CompletedTask;
    }
}

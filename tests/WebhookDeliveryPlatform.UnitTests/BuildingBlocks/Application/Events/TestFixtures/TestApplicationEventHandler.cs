using WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;

namespace WebhookDeliveryPlatform.UnitTests.BuildingBlocks.Application.Events.TestFixtures;

internal sealed class TestApplicationEventHandler
    : IApplicationEventHandler<TestApplicationEvent>
{
    public TestApplicationEvent? ReceivedEvent { get; private set; }

    public Task HandleAsync(
        TestApplicationEvent @event,
        CancellationToken cancellationToken)
    {
        ReceivedEvent = @event;

        return Task.CompletedTask;
    }
}

using WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;

namespace WebhookDeliveryPlatform.UnitTests.BuildingBlocks.Application.Events.TestFixtures;

internal sealed class ThrowingTestApplicationEventHandler
    : IApplicationEventHandler<TestApplicationEvent>
{
    public const string ErrorMessage = "Handler failed.";

    public Task HandleAsync(
        TestApplicationEvent @event,
        CancellationToken cancellationToken)
    {
        throw new InvalidOperationException(ErrorMessage);
    }
}

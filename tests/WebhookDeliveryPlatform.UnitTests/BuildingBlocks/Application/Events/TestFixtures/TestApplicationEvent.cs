using WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;

namespace WebhookDeliveryPlatform.UnitTests.BuildingBlocks.Application.Events.TestFixtures;

internal sealed class TestApplicationEvent(Guid id) : IApplicationEvent
{
    public Guid Id { get; } = id;
}

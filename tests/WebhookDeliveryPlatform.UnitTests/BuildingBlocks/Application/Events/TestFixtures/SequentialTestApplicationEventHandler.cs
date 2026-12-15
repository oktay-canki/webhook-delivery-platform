using WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;

namespace WebhookDeliveryPlatform.UnitTests.BuildingBlocks.Application.Events.TestFixtures;

internal sealed class SequentialTestApplicationEventHandler(
    string name,
    List<string> executionLog,
    Func<Task>? action = null
) : IApplicationEventHandler<TestApplicationEvent>
{
    public async Task HandleAsync(
        TestApplicationEvent @event,
        CancellationToken cancellationToken)
    {
        executionLog.Add($"{name}-started");

        if (action is not null)
            await action();

        executionLog.Add($"{name}-completed");
    }
}

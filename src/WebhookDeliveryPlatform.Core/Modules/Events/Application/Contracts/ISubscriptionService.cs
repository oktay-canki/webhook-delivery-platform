using WebhookDeliveryPlatform.Core.Modules.Events.Application.DTOs;

namespace WebhookDeliveryPlatform.Core.Modules.Events.Application.Contracts;

public interface ISubscriptionService
{
    Task<SubscriptionDto?> GetByIdAsync(
        Guid accountId,
        Guid endpointId,
        Guid subscriptionId,
        CancellationToken cancellationToken = default);
}

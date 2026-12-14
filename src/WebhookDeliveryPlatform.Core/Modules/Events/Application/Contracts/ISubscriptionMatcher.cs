using WebhookDeliveryPlatform.Core.Modules.Events.Application.DTOs;

namespace WebhookDeliveryPlatform.Core.Modules.Events.Application.Contracts;

public interface ISubscriptionMatcher
{
    Task<IReadOnlyCollection<MatchingSubscriptionDto>> MatchAsync(
        Guid accountId,
        string eventType,
        CancellationToken cancellationToken = default);
}

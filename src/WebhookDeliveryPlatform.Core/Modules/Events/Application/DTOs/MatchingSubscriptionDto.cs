namespace WebhookDeliveryPlatform.Core.Modules.Events.Application.DTOs;

public sealed record MatchingSubscriptionDto(
    Guid SubscriptionId,
    Guid EndpointId
);

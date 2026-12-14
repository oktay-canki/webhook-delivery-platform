namespace WebhookDeliveryPlatform.Core.Modules.Deliveries.Application.DTOs;

public sealed record CreateDeliveryRequestDto(
    Guid AccountId,
    Guid EventId,
    Guid SubscriptionId,
    Guid EndpointId
);

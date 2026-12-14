namespace WebhookDeliveryPlatform.Core.Modules.Events.Application.DTOs;

public sealed record SubscriptionDto(
    Guid Id,
    Guid EndpointId,
    IReadOnlyCollection<string> EventTypes,
    bool IsEnabled
);

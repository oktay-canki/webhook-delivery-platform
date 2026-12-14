using WebhookDeliveryPlatform.Core.Modules.Deliveries.Domain.Enums;

namespace WebhookDeliveryPlatform.Core.Modules.Deliveries.Application.DTOs;

public sealed record DeliveryDto(
    Guid Id,
    Guid AccountId,
    Guid EndpointId,
    Guid EventId,
    Guid SubscriptionId,
    DeliveryStatus Status,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    DateTime? NextAttemptAt,
    string? FailureReason
);

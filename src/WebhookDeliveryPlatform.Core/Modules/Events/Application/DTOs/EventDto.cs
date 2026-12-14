using System.Text.Json;

namespace WebhookDeliveryPlatform.Core.Modules.Events.Application.DTOs;

public sealed record EventDto(
    Guid Id,
    Guid AccountId,
    string IdempotencyKey,
    string EventType,
    JsonElement Payload,
    DateTime CreatedAt
);

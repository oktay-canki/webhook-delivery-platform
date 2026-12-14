using System.Text.Json;

namespace WebhookDeliveryPlatform.Core.Modules.Events.Application.DTOs;

public sealed record IngestEventRequestDto(
    string IdempotencyKey,
    string EventType,
    JsonElement Payload
);

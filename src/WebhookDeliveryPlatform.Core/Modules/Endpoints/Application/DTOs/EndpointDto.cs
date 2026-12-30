using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.Enums;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.DTOs;

public sealed record EndpointDto(
    Guid Id,
    Guid AccountId,
    string Url,
    EndpointStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

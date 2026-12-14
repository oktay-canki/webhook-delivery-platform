using WebhookDeliveryPlatform.Core.Modules.Deliveries.Domain.Enums;

namespace WebhookDeliveryPlatform.Core.Modules.Deliveries.Application.DTOs;

public sealed record ReplayDeliveryResultDto(
    Guid OriginalDeliveryId,
    Guid NewDeliveryId,
    DeliveryStatus Status
);

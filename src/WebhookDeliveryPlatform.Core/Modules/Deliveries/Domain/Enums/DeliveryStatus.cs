namespace WebhookDeliveryPlatform.Core.Modules.Deliveries.Domain.Enums;

public enum DeliveryStatus
{
    Pending = 1,
    Processing = 2,
    Succeeded = 3,
    RetryScheduled = 4,
    Failed = 5
}

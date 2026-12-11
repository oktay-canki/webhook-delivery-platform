namespace WebhookDeliveryPlatform.Core.BuildingBlocks.Configuration;

public sealed class WebhookDeliveryOptions
{
    public const string SectionName = "WebhookDelivery";

    public int TimeoutSeconds { get; set; } = 10;

    public int MaxAttempts { get; set; } = 8;

    public int InitialRetryDelaySeconds { get; set; } = 5;

    public int MaxRetryDelaySeconds { get; set; } = 3600;
}

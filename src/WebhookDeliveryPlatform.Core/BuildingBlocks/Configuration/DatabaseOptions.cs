namespace WebhookDeliveryPlatform.Core.BuildingBlocks.Configuration;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public string ConnectionString { get; set; } = string.Empty;
}

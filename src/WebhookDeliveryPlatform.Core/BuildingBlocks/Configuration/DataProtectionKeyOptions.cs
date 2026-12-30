namespace WebhookDeliveryPlatform.Core.BuildingBlocks.Configuration;

public sealed class DataProtectionKeyOptions
{
    public const string SectionName = "DataProtection";

    public string CertificatePath { get; init; } = string.Empty;

    public string CertificatePasswordFilePath { get; init; } = string.Empty;
}

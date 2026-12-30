using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Configuration;
using WebhookDeliveryPlatform.Core.Infrastructure.Persistence;

namespace WebhookDeliveryPlatform.Core.Infrastructure.Security;

public static class DataProtectionDependencyInjection
{
    public static IServiceCollection AddPlatformDataProtection(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var options = configuration
            .GetRequiredSection(DataProtectionKeyOptions.SectionName)
            .Get<DataProtectionKeyOptions>()
            ?? throw new InvalidOperationException(
                "Data Protection configuration is missing.");

        var password = File.ReadAllText(options.CertificatePasswordFilePath)
            .TrimEnd('\r', '\n');

        var certificate = X509CertificateLoader.LoadPkcs12FromFile(
            options.CertificatePath,
            password,
            X509KeyStorageFlags.EphemeralKeySet);

        if (!certificate.HasPrivateKey)
        {
            certificate.Dispose();
            throw new InvalidOperationException(
                "Data Protection certificate must contain a private key.");
        }

        services.AddSingleton(certificate);

        services
            .AddDataProtection()
            .SetApplicationName("WebhookDeliveryPlatform")
            .PersistKeysToDbContext<AppDbContext>()
            .ProtectKeysWithCertificate(certificate);

        return services;
    }
}

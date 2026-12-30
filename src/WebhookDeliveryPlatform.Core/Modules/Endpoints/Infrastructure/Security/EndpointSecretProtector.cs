using Microsoft.AspNetCore.DataProtection;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Security;

internal sealed class EndpointSecretProtector : IEndpointSecretProtector
{
    private readonly IDataProtector _protector;

    public EndpointSecretProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector(
            "WebhookDeliveryPlatform.Endpoints.SigningSecret.v1");
    }

    public string Protect(string plaintext)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintext);

        return _protector.Protect(plaintext);
    }

    public string Unprotect(string protectedValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedValue);

        return _protector.Unprotect(protectedValue);
    }
}

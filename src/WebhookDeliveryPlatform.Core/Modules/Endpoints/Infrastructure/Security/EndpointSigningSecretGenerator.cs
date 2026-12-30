using System.Security.Cryptography;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Security;

internal sealed class EndpointSigningSecretGenerator
    : IEndpointSigningSecretGenerator
{
    public string Generate()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);

        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}

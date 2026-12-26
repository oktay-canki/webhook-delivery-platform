using System.Security.Cryptography;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Security;

public sealed class ApiKeyGenerator : IApiKeyGenerator
{
    private const int _keySizeBytes = 32;
    private const string _prefix = "wdp_";

    public string Generate()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(_keySizeBytes);

        var encodedKey = Convert.ToBase64String(randomBytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        return $"{_prefix}{encodedKey}";
    }
}

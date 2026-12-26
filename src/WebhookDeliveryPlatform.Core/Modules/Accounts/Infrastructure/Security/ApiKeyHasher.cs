using System.Security.Cryptography;
using System.Text;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Security;

public sealed class ApiKeyHasher : IApiKeyHasher
{
    public string Hash(string rawApiKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawApiKey);

        var bytes = Encoding.UTF8.GetBytes(rawApiKey);
        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}

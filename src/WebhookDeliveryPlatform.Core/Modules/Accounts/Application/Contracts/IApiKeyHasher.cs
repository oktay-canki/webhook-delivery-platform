namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;

public interface IApiKeyHasher
{
    string Hash(string rawApiKey);
}

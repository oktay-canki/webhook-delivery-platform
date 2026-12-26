using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;

public interface IApiKeyRepository
{
    Task<ApiKey?> GetByIdAsync(
        Guid apiKeyId,
        CancellationToken cancellationToken = default);

    Task<ApiKey?> GetByHashAsync(
        string keyHash,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ApiKey apiKey,
        CancellationToken cancellationToken = default);
}

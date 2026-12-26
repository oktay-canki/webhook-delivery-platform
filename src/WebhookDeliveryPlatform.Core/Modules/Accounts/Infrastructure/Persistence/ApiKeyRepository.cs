using Microsoft.EntityFrameworkCore;
using WebhookDeliveryPlatform.Core.Infrastructure.Persistence;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Persistence;

public sealed class ApiKeyRepository(AppDbContext dbContext)
    : IApiKeyRepository
{
    public async Task<ApiKey?> GetByIdAsync(
        Guid apiKeyId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ApiKeys
            .FirstOrDefaultAsync(
                apiKey => apiKey.Id == apiKeyId,
                cancellationToken);
    }

    public async Task<ApiKey?> GetByHashAsync(
        string keyHash,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ApiKeys
            .FirstOrDefaultAsync(
                apiKey => apiKey.KeyHash == keyHash,
                cancellationToken);
    }

    public async Task AddAsync(
        ApiKey apiKey,
        CancellationToken cancellationToken = default)
    {
        await dbContext.ApiKeys.AddAsync(
            apiKey,
            cancellationToken);
    }
}

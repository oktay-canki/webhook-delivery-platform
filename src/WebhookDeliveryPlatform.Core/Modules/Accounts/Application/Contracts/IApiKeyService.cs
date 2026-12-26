using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.DTOs;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;

public interface IApiKeyService
{
    Task<ApiKeyCreatedDto> CreateAsync(
        Guid accountId,
        CancellationToken cancellationToken = default);

    Task RevokeAsync(
        Guid apiKeyId,
        CancellationToken cancellationToken = default);
}

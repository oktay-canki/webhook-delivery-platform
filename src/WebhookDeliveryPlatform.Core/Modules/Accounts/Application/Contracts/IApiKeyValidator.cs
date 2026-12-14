using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.DTOs;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;

public interface IApiKeyValidator
{
    Task<ApiKeyValidationResultDto> ValidateAsync(
        string apiKey,
        CancellationToken cancellationToken = default);
}

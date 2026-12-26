using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.DTOs;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Enums;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Services;

public sealed class ApiKeyValidator(
    IApiKeyRepository apiKeyRepository,
    IAccountRepository accountRepository,
    IApiKeyHasher apiKeyHasher) : IApiKeyValidator
{
    public async Task<ApiKeyValidationResultDto> ValidateAsync(
        string apiKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new ApiKeyValidationResultDto(false, null);
        }

        var keyHash = apiKeyHasher.Hash(apiKey);

        var storedApiKey = await apiKeyRepository.GetByHashAsync(
            keyHash,
            cancellationToken);

        if (storedApiKey is null || !storedApiKey.IsActive)
        {
            return new ApiKeyValidationResultDto(false, null);
        }

        var account = await accountRepository.GetByIdAsync(
            storedApiKey.AccountId,
            cancellationToken);

        if (account is null || account.Status != AccountStatus.Active)
        {
            return new ApiKeyValidationResultDto(false, null);
        }

        return new ApiKeyValidationResultDto(true, account.Id);
    }
}

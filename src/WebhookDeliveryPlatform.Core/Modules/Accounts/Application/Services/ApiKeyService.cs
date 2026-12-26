using WebhookDeliveryPlatform.Core.BuildingBlocks.Application;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Exceptions;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.DTOs;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Enums;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Services;

public sealed class ApiKeyService(
    IAccountRepository accountRepository,
    IApiKeyRepository apiKeyRepository,
    IApiKeyGenerator apiKeyGenerator,
    IApiKeyHasher apiKeyHasher,
    IUnitOfWork unitOfWork) : IApiKeyService
{
    public async Task<ApiKeyCreatedDto> CreateAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        if (accountId == Guid.Empty)
        {
            throw new ValidationException(
                new Dictionary<string, string[]>
                {
                    ["accountId"] = ["Account ID is required."]
                });
        }

        var account = await accountRepository.GetByIdAsync(
            accountId,
            cancellationToken);

        if (account is null)
        {
            throw new NotFoundException(
                $"Account with ID '{accountId}' was not found.");
        }

        if (account.Status != AccountStatus.Active)
        {
            throw new ConflictException(
                "Cannot create an API key for an inactive account.");
        }

        var rawKey = apiKeyGenerator.Generate();
        var keyHash = apiKeyHasher.Hash(rawKey);

        var apiKey = new Domain.Entities.ApiKey(accountId, keyHash);

        await apiKeyRepository.AddAsync(apiKey, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ApiKeyCreatedDto(
            apiKey.Id,
            apiKey.AccountId,
            rawKey,
            apiKey.CreatedAt);
    }

    public async Task RevokeAsync(
        Guid apiKeyId,
        CancellationToken cancellationToken = default)
    {
        if (apiKeyId == Guid.Empty)
        {
            throw new ValidationException(
                new Dictionary<string, string[]>
                {
                    ["apiKeyId"] = ["API key ID is required."]
                });
        }

        var apiKey = await apiKeyRepository.GetByIdAsync(
            apiKeyId,
            cancellationToken);

        if (apiKey is null)
        {
            throw new NotFoundException(
                $"API key with ID '{apiKeyId}' was not found.");
        }

        if (!apiKey.IsActive)
        {
            return;
        }

        apiKey.Revoke();

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

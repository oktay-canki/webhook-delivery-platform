namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.DTOs;

public sealed record ApiKeyValidationResultDto(
    bool IsValid,
    Guid? AccountId
);

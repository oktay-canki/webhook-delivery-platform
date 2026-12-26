namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.DTOs;

public sealed record ApiKeyCreatedDto(
    Guid Id,
    Guid AccountId,
    string RawKey,
    DateTimeOffset CreatedAt
);

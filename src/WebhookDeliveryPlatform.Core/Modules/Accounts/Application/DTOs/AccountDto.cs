using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Enums;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.DTOs;

public sealed record AccountDto(
    Guid Id,
    string Name,
    AccountStatus Status);

using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.DTOs;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;

public interface IAccountService
{
    Task<bool> ExistsAsync(
        Guid accountId,
        CancellationToken cancellationToken = default);

    Task<AccountDto?> GetByIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default);

    Task<AccountDto> CreateAsync(
        string name,
        CancellationToken cancellationToken = default);
}

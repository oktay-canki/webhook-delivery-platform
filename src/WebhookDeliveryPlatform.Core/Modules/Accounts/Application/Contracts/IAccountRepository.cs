using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(
    Guid accountId,
    CancellationToken cancellationToken = default);

    Task AddAsync(
        Account account,
        CancellationToken cancellationToken = default);
}

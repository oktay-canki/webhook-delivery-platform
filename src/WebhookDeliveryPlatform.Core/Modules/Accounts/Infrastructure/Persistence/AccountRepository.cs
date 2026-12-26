using Microsoft.EntityFrameworkCore;
using WebhookDeliveryPlatform.Core.Infrastructure.Persistence;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Persistence;

public sealed class AccountRepository(AppDbContext dbContext) : IAccountRepository
{
    public async Task<Account?> GetByIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Accounts
            .FirstOrDefaultAsync(
                account => account.Id == accountId,
                cancellationToken);
    }

    public async Task AddAsync(
        Account account,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Accounts.AddAsync(account, cancellationToken);
    }
}

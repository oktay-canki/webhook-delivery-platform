using WebhookDeliveryPlatform.Core.BuildingBlocks.Application;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Exceptions;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.DTOs;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Services;

public sealed class AccountService(
    IAccountRepository accountRepository,
    IUnitOfWork unitOfWork) : IAccountService
{
    public async Task<bool> ExistsAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(
            accountId,
            cancellationToken);

        return account is not null;
    }

    public async Task<AccountDto?> GetByIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(
            accountId,
            cancellationToken);

        return account is null ? null : MapToDto(account);
    }

    public async Task<AccountDto> CreateAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        var account = new Account(name);

        await accountRepository.AddAsync(
            account,
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(account);
    }

    public async Task DeactivateAsync(
    Guid accountId,
    CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(
            accountId,
            cancellationToken);

        if (account is null)
            throw new NotFoundException(
                $"Account with ID '{accountId}' was not found.");

        account.Deactivate();

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static AccountDto MapToDto(Account account)
    {
        return new AccountDto(
            account.Id,
            account.Name,
            account.Status
        );
    }
}


using Microsoft.EntityFrameworkCore;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Persistence;
using WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

namespace WebhookDeliveryPlatform.IntegrationTests.Modules.Accounts.Infrastructure.Persistence;

[Collection(IntegrationTestCollection.Name)]
public sealed class AccountRepositoryTests(IntegrationTestFixture fixture)
{
    private readonly AccountRepository _sut = new(fixture.DbContext);

    [Fact]
    public async Task AddAsync_ShouldPersistAccount()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = new Account("Test Account");

        // Act
        await _sut.AddAsync(account);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var persistedAccount = await _sut.GetByIdAsync(account.Id);

        // Assert
        Assert.NotNull(persistedAccount);
        Assert.Equal(account.Id, persistedAccount.Id);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnAccount()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreatePersistedAccountAsync();

        // Act
        var result = await _sut.GetByIdAsync(account.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(account.Id, result.Id);
        Assert.Equal(account.Name, result.Name);
        Assert.Equal(account.Status, result.Status);
        Assert.Equal(
            account.CreatedAt.AddTicks(-(account.CreatedAt.Ticks % 10)),
            result.CreatedAt);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenAccountDoesNotExist()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        // Act
        var result = await _sut.GetByIdAsync(Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task AddAsync_ShouldPersistAccountProperties()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = new Account("Test Account");
        var expectedName = account.Name;
        var expectedStatus = account.Status;
        var expectedCreatedAt = account.CreatedAt;

        // Act
        await _sut.AddAsync(account);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var persistedAccount = await _sut.GetByIdAsync(account.Id);

        // Assert
        Assert.NotNull(persistedAccount);
        Assert.Equal(expectedName, persistedAccount.Name);
        Assert.Equal(expectedStatus, persistedAccount.Status);

        Assert.Equal(
            expectedCreatedAt.Ticks - expectedCreatedAt.Ticks % 10,
            persistedAccount.CreatedAt.Ticks);
    }

    [Fact]
    public async Task DeleteAccount_ShouldRejectDeletion_WhenAccountHasApiKeys()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreatePersistedAccountAsync();

        var apiKey = new ApiKey(
            account.Id,
            $"HASH_{Guid.NewGuid():N}");

        fixture.DbContext.ApiKeys.Add(apiKey);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var persistedAccount = await fixture.DbContext.Accounts
            .SingleAsync(x => x.Id == account.Id);

        // Act
        fixture.DbContext.Accounts.Remove(persistedAccount);

        // Assert
        await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.DbContext.SaveChangesAsync());
    }

    private async Task<Account> CreatePersistedAccountAsync()
    {
        var account = new Account("Test Account");

        await _sut.AddAsync(account);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        return account;
    }
}

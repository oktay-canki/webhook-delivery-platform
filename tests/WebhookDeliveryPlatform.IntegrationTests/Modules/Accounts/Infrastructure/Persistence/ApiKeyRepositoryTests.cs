using Microsoft.EntityFrameworkCore;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Persistence;
using WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

namespace WebhookDeliveryPlatform.IntegrationTests.Modules.Accounts.Infrastructure.Persistence;

[Collection(IntegrationTestCollection.Name)]
public sealed class ApiKeyRepositoryTests(IntegrationTestFixture fixture)
{
    private readonly ApiKeyRepository _sut = new(fixture.DbContext);

    [Fact]
    public async Task AddAsync_ShouldPersistApiKey()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var apiKey = CreateApiKey(account.Id);

        // Act
        await _sut.AddAsync(apiKey);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var persistedApiKey = await _sut.GetByIdAsync(apiKey.Id);

        // Assert
        Assert.NotNull(persistedApiKey);
        Assert.Equal(apiKey.Id, persistedApiKey.Id);
        Assert.Equal(account.Id, persistedApiKey.AccountId);
        Assert.Equal(apiKey.KeyHash, persistedApiKey.KeyHash);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnApiKey()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var apiKey = await CreatePersistedApiKeyAsync();

        // Act
        var result = await _sut.GetByIdAsync(apiKey.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(apiKey.Id, result.Id);
        Assert.Equal(apiKey.AccountId, result.AccountId);
        Assert.Equal(apiKey.KeyHash, result.KeyHash);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenApiKeyDoesNotExist()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        // Act
        var result = await _sut.GetByIdAsync(Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByHashAsync_ShouldReturnApiKey()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var apiKey = await CreatePersistedApiKeyAsync();

        // Act
        var result = await _sut.GetByHashAsync(apiKey.KeyHash);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(apiKey.Id, result.Id);
        Assert.Equal(apiKey.AccountId, result.AccountId);
        Assert.Equal(apiKey.KeyHash, result.KeyHash);
    }

    [Fact]
    public async Task GetByHashAsync_ShouldReturnNull_WhenHashDoesNotExist()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        // Act
        var result = await _sut.GetByHashAsync("UNKNOWN_HASH");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task AddAsync_ShouldPersistRevokedAt()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var apiKey = CreateApiKey(account.Id);

        apiKey.Revoke();

        var expectedRevokedAt = new DateTimeOffset(
            apiKey.RevokedAt!.Value.Ticks -
            apiKey.RevokedAt.Value.Ticks % 10,
            TimeSpan.Zero);

        // Act
        await _sut.AddAsync(apiKey);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var persistedApiKey = await _sut.GetByIdAsync(apiKey.Id);

        // Assert
        Assert.NotNull(persistedApiKey);
        Assert.Equal(expectedRevokedAt, persistedApiKey.RevokedAt);
        Assert.False(persistedApiKey.IsActive);
    }

    [Fact]
    public async Task AddAsync_ShouldRejectDuplicateKeyHash()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();

        const string duplicateHash = "DUPLICATE_HASH";

        var firstApiKey = CreateApiKey(account.Id, duplicateHash);
        var secondApiKey = CreateApiKey(account.Id, duplicateHash);

        await _sut.AddAsync(firstApiKey);
        await fixture.DbContext.SaveChangesAsync();

        // Act
        await _sut.AddAsync(secondApiKey);

        // Assert
        await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.DbContext.SaveChangesAsync());
    }

    [Fact]
    public async Task AddAsync_ShouldRejectApiKeyWithNonexistentAccount()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var apiKey = CreateApiKey(Guid.NewGuid());

        // Act
        await _sut.AddAsync(apiKey);

        // Assert
        await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.DbContext.SaveChangesAsync());
    }

    private async Task<Account> CreateAccountAsync()
    {
        var account = new Account("Test Account");

        fixture.DbContext.Accounts.Add(account);
        await fixture.DbContext.SaveChangesAsync();

        return account;
    }

    private async Task<ApiKey> CreatePersistedApiKeyAsync()
    {
        var account = await CreateAccountAsync();
        var apiKey = CreateApiKey(account.Id);

        await _sut.AddAsync(apiKey);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        return apiKey;
    }

    private static ApiKey CreateApiKey(
        Guid accountId,
        string? keyHash = null)
    {
        return new ApiKey(
            accountId,
            keyHash ?? $"HASH_{Guid.NewGuid():N}");
    }
}

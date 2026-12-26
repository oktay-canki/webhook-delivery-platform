using Microsoft.EntityFrameworkCore;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Services;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Persistence;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Security;
using WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

namespace WebhookDeliveryPlatform.IntegrationTests.Modules.Accounts.Application.Services;

[Collection(IntegrationTestCollection.Name)]
public sealed class ApiKeyServiceIntegrationTests(IntegrationTestFixture fixture)
{
    private ApiKeyService CreateSut()
    {
        var accountRepository = new AccountRepository(fixture.DbContext);
        var apiKeyRepository = new ApiKeyRepository(fixture.DbContext);
        var apiKeyGenerator = new ApiKeyGenerator();
        var apiKeyHasher = new ApiKeyHasher();

        return new ApiKeyService(
            accountRepository,
            apiKeyRepository,
            apiKeyGenerator,
            apiKeyHasher,
            fixture.DbContext);
    }

    [Fact]
    public async Task CreateAsync_ShouldPersistApiKeyAndReturnRawKey()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var sut = CreateSut();

        // Act
        var result = await sut.CreateAsync(account.Id);

        fixture.DbContext.ChangeTracker.Clear();

        var persistedApiKey = await fixture.DbContext.ApiKeys
            .AsNoTracking()
            .SingleAsync(apiKey => apiKey.Id == result.Id);

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(result.RawKey));
        Assert.Equal(account.Id, result.AccountId);
        Assert.Equal(account.Id, persistedApiKey.AccountId);
        Assert.Equal(new ApiKeyHasher().Hash(result.RawKey), persistedApiKey.KeyHash);
        Assert.NotEqual(result.RawKey, persistedApiKey.KeyHash);
    }

    [Fact]
    public async Task CreateAsync_ShouldNotPersistRawApiKey()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var sut = CreateSut();

        // Act
        var result = await sut.CreateAsync(account.Id);

        fixture.DbContext.ChangeTracker.Clear();

        var persistedApiKey = await fixture.DbContext.ApiKeys
            .AsNoTracking()
            .SingleAsync(apiKey => apiKey.Id == result.Id);

        // Assert
        Assert.NotEqual(result.RawKey, persistedApiKey.KeyHash);
        Assert.Equal(new ApiKeyHasher().Hash(result.RawKey), persistedApiKey.KeyHash);
    }

    [Fact]
    public async Task CreateAsync_ShouldPersistApiKeyForCorrectAccount()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var firstAccount = await CreateAccountAsync("First Account");
        var secondAccount = await CreateAccountAsync("Second Account");

        var sut = CreateSut();

        // Act
        var result = await sut.CreateAsync(secondAccount.Id);

        fixture.DbContext.ChangeTracker.Clear();

        var persistedApiKey = await fixture.DbContext.ApiKeys
            .AsNoTracking()
            .SingleAsync(apiKey => apiKey.Id == result.Id);

        // Assert
        Assert.Equal(secondAccount.Id, persistedApiKey.AccountId);
        Assert.NotEqual(firstAccount.Id, persistedApiKey.AccountId);
    }

    [Fact]
    public async Task RevokeAsync_ShouldPersistRevocation()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var sut = CreateSut();

        var createdApiKey = await sut.CreateAsync(account.Id);

        // Act
        await sut.RevokeAsync(createdApiKey.Id);

        fixture.DbContext.ChangeTracker.Clear();

        var persistedApiKey = await fixture.DbContext.ApiKeys
            .AsNoTracking()
            .SingleAsync(apiKey => apiKey.Id == createdApiKey.Id);

        // Assert
        Assert.False(persistedApiKey.IsActive);
        Assert.NotNull(persistedApiKey.RevokedAt);
    }

    [Fact]
    public async Task RevokeAsync_ShouldNotChangeExistingRevocationTimestamp()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var sut = CreateSut();

        var createdApiKey = await sut.CreateAsync(account.Id);

        await sut.RevokeAsync(createdApiKey.Id);

        fixture.DbContext.ChangeTracker.Clear();

        var firstRevocation = await fixture.DbContext.ApiKeys
            .AsNoTracking()
            .SingleAsync(apiKey => apiKey.Id == createdApiKey.Id);

        var originalRevokedAt = firstRevocation.RevokedAt;

        // Act
        await sut.RevokeAsync(createdApiKey.Id);

        fixture.DbContext.ChangeTracker.Clear();

        var secondRevocation = await fixture.DbContext.ApiKeys
            .AsNoTracking()
            .SingleAsync(apiKey => apiKey.Id == createdApiKey.Id);

        // Assert
        Assert.NotNull(originalRevokedAt);
        Assert.Equal(originalRevokedAt, secondRevocation.RevokedAt);
        Assert.False(secondRevocation.IsActive);
    }

    [Fact]
    public async Task CreateAsync_ShouldAllowMultipleKeysForSameAccount()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var sut = CreateSut();

        // Act
        var firstKey = await sut.CreateAsync(account.Id);
        var secondKey = await sut.CreateAsync(account.Id);

        fixture.DbContext.ChangeTracker.Clear();

        var persistedKeys = await fixture.DbContext.ApiKeys
            .AsNoTracking()
            .Where(apiKey => apiKey.AccountId == account.Id)
            .ToListAsync();

        // Assert
        Assert.Equal(2, persistedKeys.Count);
        Assert.Contains(persistedKeys, key => key.Id == firstKey.Id);
        Assert.Contains(persistedKeys, key => key.Id == secondKey.Id);
        Assert.NotEqual(firstKey.RawKey, secondKey.RawKey);
    }

    [Fact]
    public async Task CreateAndRevokeApiKey_ShouldUpdateValidationResult()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = new Account("Test Account");

        fixture.DbContext.Accounts.Add(account);
        await fixture.DbContext.SaveChangesAsync();

        var accountRepository = new AccountRepository(fixture.DbContext);
        var apiKeyRepository = new ApiKeyRepository(fixture.DbContext);
        var apiKeyGenerator = new ApiKeyGenerator();
        var apiKeyHasher = new ApiKeyHasher();

        var service = new ApiKeyService(
            accountRepository,
            apiKeyRepository,
            apiKeyGenerator,
            apiKeyHasher,
            fixture.DbContext);

        var validator = new ApiKeyValidator(
            apiKeyRepository,
            accountRepository,
            apiKeyHasher);

        // Act: Create API key
        var createdApiKey = await service.CreateAsync(account.Id);

        // Validate before revocation
        fixture.DbContext.ChangeTracker.Clear();

        var initialValidation = await validator.ValidateAsync(
            createdApiKey.RawKey);

        // Revoke API key
        await service.RevokeAsync(createdApiKey.Id);

        // Validate after revocation
        fixture.DbContext.ChangeTracker.Clear();

        var revokedValidation = await validator.ValidateAsync(
            createdApiKey.RawKey);

        // Assert
        Assert.True(initialValidation.IsValid);
        Assert.Equal(account.Id, initialValidation.AccountId);

        Assert.False(revokedValidation.IsValid);
        Assert.Null(revokedValidation.AccountId);
    }

    private async Task<Account> CreateAccountAsync(string name = "Test Account")
    {
        var account = new Account(name);

        fixture.DbContext.Accounts.Add(account);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        return account;
    }
}

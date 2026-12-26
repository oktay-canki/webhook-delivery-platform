using Microsoft.EntityFrameworkCore;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Services;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Persistence;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Security;
using WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

namespace WebhookDeliveryPlatform.IntegrationTests.Modules.Accounts.Application.Services;

[Collection(IntegrationTestCollection.Name)]
public sealed class ApiKeyValidatorTests(IntegrationTestFixture fixture)
{
    private ApiKeyValidator CreateSut()
    {
        var apiKeyRepository = new ApiKeyRepository(fixture.DbContext);
        var accountRepository = new AccountRepository(fixture.DbContext);
        var apiKeyHasher = new ApiKeyHasher();

        return new ApiKeyValidator(
            apiKeyRepository,
            accountRepository,
            apiKeyHasher);
    }

    [Fact]
    public async Task ValidateAsync_ShouldAcceptPersistedApiKey()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var (_, rawKey) = await CreatePersistedApiKeyAsync();
        var sut = CreateSut();

        // Act
        var result = await sut.ValidateAsync(rawKey);

        // Assert
        Assert.True(result.IsValid);
        Assert.NotNull(result.AccountId);
    }

    [Fact]
    public async Task ValidateAsync_ShouldRejectUnknownApiKey()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var sut = CreateSut();

        // Act
        var result = await sut.ValidateAsync("wdp_unknown_key");

        // Assert
        Assert.False(result.IsValid);
        Assert.Null(result.AccountId);
    }

    [Fact]
    public async Task ValidateAsync_ShouldRejectRevokedApiKey()
    {
        await fixture.ResetDatabaseAsync();

        var (apiKey, rawKey) = await CreatePersistedApiKeyAsync();

        var persistedApiKey = await fixture.DbContext.ApiKeys
            .SingleAsync(key => key.Id == apiKey.Id);

        persistedApiKey.Revoke();
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var sut = CreateSut();

        var result = await sut.ValidateAsync(rawKey);

        Assert.False(result.IsValid);
        Assert.Null(result.AccountId);
    }

    [Fact]
    public async Task ValidateAsync_ShouldRejectApiKeyWhenAccountIsInactive()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var (apiKey, rawKey) = await CreatePersistedApiKeyAsync();

        var account = await fixture.DbContext.Accounts
            .SingleAsync(account => account.Id == apiKey.AccountId);

        account.Deactivate();
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var sut = CreateSut();

        // Act
        var result = await sut.ValidateAsync(rawKey);

        // Assert
        Assert.False(result.IsValid);
        Assert.Null(result.AccountId);
    }

    [Fact]
    public async Task ValidateAsync_ShouldAcceptApiKeyAfterAccountIsReactivated()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var (apiKey, rawKey) = await CreatePersistedApiKeyAsync();

        var account = await fixture.DbContext.Accounts
            .SingleAsync(account => account.Id == apiKey.AccountId);

        account.Deactivate();
        await fixture.DbContext.SaveChangesAsync();

        account.Activate();
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var sut = CreateSut();

        // Act
        var result = await sut.ValidateAsync(rawKey);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(apiKey.AccountId, result.AccountId);
    }

    [Fact]
    public async Task ValidateAsync_ShouldRejectRevokedKeyAfterSuccessfulValidation()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var (apiKey, rawKey) = await CreatePersistedApiKeyAsync();
        var sut = CreateSut();

        // Act: Validate before revocation.
        var initialResult = await sut.ValidateAsync(rawKey);

        // Revoke the persisted key.
        var persistedApiKey = await fixture.DbContext.ApiKeys
            .SingleAsync(key => key.Id == apiKey.Id);

        persistedApiKey.Revoke();
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        // Validate again after revocation.
        var revokedResult = await sut.ValidateAsync(rawKey);

        // Assert
        Assert.True(initialResult.IsValid);
        Assert.Equal(apiKey.AccountId, initialResult.AccountId);

        Assert.False(revokedResult.IsValid);
        Assert.Null(revokedResult.AccountId);
    }

    private async Task<(ApiKey ApiKey, string RawKey)> CreatePersistedApiKeyAsync()
    {
        var account = new Account("Test Account");

        fixture.DbContext.Accounts.Add(account);
        await fixture.DbContext.SaveChangesAsync();

        var generator = new ApiKeyGenerator();
        var hasher = new ApiKeyHasher();

        var rawKey = generator.Generate();
        var keyHash = hasher.Hash(rawKey);

        var apiKey = new ApiKey(account.Id, keyHash);

        fixture.DbContext.ApiKeys.Add(apiKey);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        return (apiKey, rawKey);
    }
}

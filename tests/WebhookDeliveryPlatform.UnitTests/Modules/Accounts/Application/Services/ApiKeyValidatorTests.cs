using Moq;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Services;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Accounts.Application.Services;

public sealed class ApiKeyValidatorTests
{
    private readonly Mock<IApiKeyRepository> _apiKeyRepository = new();
    private readonly Mock<IAccountRepository> _accountRepository = new();
    private readonly Mock<IApiKeyHasher> _apiKeyHasher = new();

    private readonly ApiKeyValidator _sut;

    public ApiKeyValidatorTests()
    {
        _sut = new ApiKeyValidator(
            _apiKeyRepository.Object,
            _accountRepository.Object,
            _apiKeyHasher.Object);
    }

    [Fact]
    public async Task ValidateAsync_ShouldReturnValid_WhenApiKeyExistsAndAccountIsActive()
    {
        // Arrange
        const string rawApiKey = "wdp_test-api-key";
        const string keyHash = "EXPECTED_HASH";

        var account = CreateActiveAccount();
        var apiKey = CreateApiKey(account.Id, keyHash);

        SetupApiKeyHash(rawApiKey, keyHash);
        SetupStoredApiKey(keyHash, apiKey);
        SetupAccount(account.Id, account);

        // Act
        var result = await _sut.ValidateAsync(rawApiKey);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(account.Id, result.AccountId);
    }

    [Fact]
    public async Task ValidateAsync_ShouldReturnInvalid_WhenApiKeyDoesNotExist()
    {
        // Arrange
        const string rawApiKey = "wdp_unknown-api-key";
        const string keyHash = "UNKNOWN_HASH";

        SetupApiKeyHash(rawApiKey, keyHash);
        SetupStoredApiKey(keyHash, null);

        // Act
        var result = await _sut.ValidateAsync(rawApiKey);

        // Assert
        Assert.False(result.IsValid);
        Assert.Null(result.AccountId);

        _accountRepository.Verify(
            repository => repository.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ValidateAsync_ShouldReturnInvalid_WhenApiKeyIsRevoked()
    {
        // Arrange
        const string rawApiKey = "wdp_revoked-api-key";
        const string keyHash = "REVOKED_HASH";

        var apiKey = CreateApiKey(Guid.NewGuid(), keyHash);
        apiKey.Revoke();

        SetupApiKeyHash(rawApiKey, keyHash);
        SetupStoredApiKey(keyHash, apiKey);

        // Act
        var result = await _sut.ValidateAsync(rawApiKey);

        // Assert
        Assert.False(result.IsValid);
        Assert.Null(result.AccountId);

        _accountRepository.Verify(
            repository => repository.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ValidateAsync_ShouldReturnInvalid_WhenAccountDoesNotExist()
    {
        // Arrange
        const string rawApiKey = "wdp_test-api-key";
        const string keyHash = "EXPECTED_HASH";

        var accountId = Guid.NewGuid();
        var apiKey = CreateApiKey(accountId, keyHash);

        SetupApiKeyHash(rawApiKey, keyHash);
        SetupStoredApiKey(keyHash, apiKey);

        _accountRepository
            .Setup(repository => repository.GetByIdAsync(
                accountId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Account?)null);

        // Act
        var result = await _sut.ValidateAsync(rawApiKey);

        // Assert
        Assert.False(result.IsValid);
        Assert.Null(result.AccountId);
    }

    [Fact]
    public async Task ValidateAsync_ShouldReturnInvalid_WhenAccountIsInactive()
    {
        // Arrange
        const string rawApiKey = "wdp_test-api-key";
        const string keyHash = "EXPECTED_HASH";

        var account = CreateActiveAccount();
        account.Deactivate();

        var apiKey = CreateApiKey(account.Id, keyHash);

        SetupApiKeyHash(rawApiKey, keyHash);
        SetupStoredApiKey(keyHash, apiKey);
        SetupAccount(account.Id, account);

        // Act
        var result = await _sut.ValidateAsync(rawApiKey);

        // Assert
        Assert.False(result.IsValid);
        Assert.Null(result.AccountId);
    }

    [Fact]
    public async Task ValidateAsync_ShouldHashIncomingApiKeyBeforeLookup()
    {
        // Arrange
        const string rawApiKey = "wdp_test-api-key";
        const string keyHash = "EXPECTED_HASH";

        SetupApiKeyHash(rawApiKey, keyHash);
        SetupStoredApiKey(keyHash, null);

        // Act
        await _sut.ValidateAsync(rawApiKey);

        // Assert
        _apiKeyHasher.Verify(
            hasher => hasher.Hash(rawApiKey),
            Times.Once);

        _apiKeyRepository.Verify(
            repository => repository.GetByHashAsync(
                keyHash,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _apiKeyRepository.Verify(
            repository => repository.GetByHashAsync(
                rawApiKey,
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public async Task ValidateAsync_ShouldReturnInvalid_WhenApiKeyIsEmpty(
        string? rawApiKey)
    {
        // Act
        var result = await _sut.ValidateAsync(rawApiKey!);

        // Assert
        Assert.False(result.IsValid);
        Assert.Null(result.AccountId);

        _apiKeyHasher.Verify(
            hasher => hasher.Hash(It.IsAny<string>()),
            Times.Never);

        _apiKeyRepository.Verify(
            repository => repository.GetByHashAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _accountRepository.Verify(
            repository => repository.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private void SetupApiKeyHash(string rawApiKey, string keyHash)
    {
        _apiKeyHasher
            .Setup(hasher => hasher.Hash(rawApiKey))
            .Returns(keyHash);
    }

    private void SetupStoredApiKey(string keyHash, ApiKey? apiKey)
    {
        _apiKeyRepository
            .Setup(repository => repository.GetByHashAsync(
                keyHash,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);
    }

    private void SetupAccount(Guid accountId, Account account)
    {
        _accountRepository
            .Setup(repository => repository.GetByIdAsync(
                accountId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);
    }

    private static Account CreateActiveAccount()
    {
        return new Account("Test Account");
    }

    private static ApiKey CreateApiKey(Guid accountId, string keyHash)
    {
        return new ApiKey(accountId, keyHash);
    }
}

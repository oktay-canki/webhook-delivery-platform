using Moq;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Application;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Exceptions;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Services;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Accounts.Application.Services;

public sealed class ApiKeyServiceTests
{
    private readonly Mock<IAccountRepository> _accountRepository = new();
    private readonly Mock<IApiKeyRepository> _apiKeyRepository = new();
    private readonly Mock<IApiKeyGenerator> _apiKeyGenerator = new();
    private readonly Mock<IApiKeyHasher> _apiKeyHasher = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private readonly ApiKeyService _sut;

    public ApiKeyServiceTests()
    {
        _apiKeyRepository
            .Setup(repository => repository.AddAsync(
                It.IsAny<ApiKey>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _sut = new ApiKeyService(
            _accountRepository.Object,
            _apiKeyRepository.Object,
            _apiKeyGenerator.Object,
            _apiKeyHasher.Object,
            _unitOfWork.Object);
    }

    #region CreateAsync

    [Fact]
    public async Task CreateAsync_ShouldGenerateAndPersistApiKey()
    {
        // Arrange
        var account = CreateActiveAccount();
        SetupActiveAccount(account);

        const string rawKey = "wdp_test-api-key";
        const string keyHash = "EXPECTED_HASH";

        _apiKeyGenerator
            .Setup(generator => generator.Generate())
            .Returns(rawKey);

        _apiKeyHasher
            .Setup(hasher => hasher.Hash(rawKey))
            .Returns(keyHash);

        ApiKey? persistedApiKey = null;

        _apiKeyRepository
            .Setup(repository => repository.AddAsync(
                It.IsAny<ApiKey>(),
                It.IsAny<CancellationToken>()))
            .Callback<ApiKey, CancellationToken>(
                (apiKey, _) => persistedApiKey = apiKey)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.CreateAsync(account.Id);

        // Assert
        Assert.NotNull(persistedApiKey);
        Assert.Equal(account.Id, persistedApiKey.AccountId);
        Assert.Equal(keyHash, persistedApiKey.KeyHash);

        Assert.Equal(persistedApiKey.Id, result.Id);
        Assert.Equal(account.Id, result.AccountId);
        Assert.Equal(rawKey, result.RawKey);
        Assert.Equal(persistedApiKey.CreatedAt, result.CreatedAt);

        _apiKeyGenerator.Verify(generator => generator.Generate(), Times.Once);
        _apiKeyHasher.Verify(hasher => hasher.Hash(rawKey), Times.Once);

        _apiKeyRepository.Verify(
            repository => repository.AddAsync(
                It.IsAny<ApiKey>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnRawApiKey()
    {
        // Arrange
        var account = CreateActiveAccount();

        const string rawKey = "wdp_test-api-key";

        SetupActiveAccount(account);

        _apiKeyGenerator
            .Setup(generator => generator.Generate())
            .Returns(rawKey);

        _apiKeyHasher
            .Setup(hasher => hasher.Hash(rawKey))
            .Returns("EXPECTED_HASH");

        // Act
        var result = await _sut.CreateAsync(account.Id);

        // Assert
        Assert.Equal(rawKey, result.RawKey);
    }

    [Fact]
    public async Task CreateAsync_ShouldPersistOnlyHashedApiKey()
    {
        // Arrange
        var account = CreateActiveAccount();

        const string rawKey = "wdp_test-api-key";
        const string keyHash = "EXPECTED_HASH";

        SetupActiveAccount(account);

        _apiKeyGenerator
            .Setup(generator => generator.Generate())
            .Returns(rawKey);

        _apiKeyHasher
            .Setup(hasher => hasher.Hash(rawKey))
            .Returns(keyHash);

        // Act
        await _sut.CreateAsync(account.Id);

        // Assert
        _apiKeyRepository.Verify(
            repository => repository.AddAsync(
                It.Is<ApiKey>(apiKey =>
                    apiKey.KeyHash == keyHash &&
                    apiKey.KeyHash != rawKey),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowNotFoundException_WhenAccountDoesNotExist()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _accountRepository
            .Setup(repository => repository.GetByIdAsync(
                accountId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Account?)null);

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.CreateAsync(accountId));

        // Assert
        Assert.Contains(accountId.ToString(), exception.Message);
    }

    [Fact]
    public async Task CreateAsync_ShouldSaveChangesOnce()
    {
        // Arrange
        var account = CreateActiveAccount();

        SetupActiveAccount(account);

        _apiKeyGenerator
            .Setup(generator => generator.Generate())
            .Returns("wdp_test-api-key");

        _apiKeyHasher
            .Setup(hasher => hasher.Hash("wdp_test-api-key"))
            .Returns("EXPECTED_HASH");

        // Act
        await _sut.CreateAsync(account.Id);

        // Assert
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldNotPersist_WhenAccountDoesNotExist()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _accountRepository
            .Setup(repository => repository.GetByIdAsync(
                accountId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Account?)null);

        // Act
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.CreateAsync(accountId));

        // Assert
        _apiKeyRepository.Verify(
            repository => repository.AddAsync(
                It.IsAny<ApiKey>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowValidationException_WhenAccountIdIsEmpty()
    {
        // Act
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.CreateAsync(Guid.Empty));

        // Assert
        _accountRepository.Verify(
            repository => repository.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _apiKeyRepository.Verify(
            repository => repository.AddAsync(
                It.IsAny<ApiKey>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowConflictException_WhenAccountIsInactive()
    {
        // Arrange
        var account = CreateActiveAccount();
        account.Deactivate();

        SetupActiveAccount(account);

        // Act
        await Assert.ThrowsAsync<ConflictException>(
            () => _sut.CreateAsync(account.Id));

        // Assert
        _apiKeyGenerator.Verify(
            generator => generator.Generate(),
            Times.Never);

        _apiKeyRepository.Verify(
            repository => repository.AddAsync(
                It.IsAny<ApiKey>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion

    #region RevokeAsync

    [Fact]
    public async Task RevokeAsync_ShouldRevokeApiKey()
    {
        // Arrange
        var apiKeyId = Guid.NewGuid();
        var apiKey = CreateApiKey();

        _apiKeyRepository
            .Setup(repository => repository.GetByIdAsync(
                apiKeyId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);

        // Act
        await _sut.RevokeAsync(apiKeyId);

        // Assert
        Assert.False(apiKey.IsActive);
        Assert.NotNull(apiKey.RevokedAt);
    }

    [Fact]
    public async Task RevokeAsync_ShouldSaveChangesOnce()
    {
        // Arrange
        var apiKeyId = Guid.NewGuid();
        var apiKey = CreateApiKey();

        _apiKeyRepository
            .Setup(repository => repository.GetByIdAsync(
                apiKeyId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);

        // Act
        await _sut.RevokeAsync(apiKeyId);

        // Assert
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RevokeAsync_ShouldThrowNotFoundException_WhenApiKeyDoesNotExist()
    {
        // Arrange
        var apiKeyId = Guid.NewGuid();

        _apiKeyRepository
            .Setup(repository => repository.GetByIdAsync(
                apiKeyId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApiKey?)null);

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.RevokeAsync(apiKeyId));

        // Assert
        Assert.Contains(apiKeyId.ToString(), exception.Message);
    }

    [Fact]
    public async Task RevokeAsync_ShouldNotSaveChanges_WhenApiKeyDoesNotExist()
    {
        // Arrange
        var apiKeyId = Guid.NewGuid();

        _apiKeyRepository
            .Setup(repository => repository.GetByIdAsync(
                apiKeyId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApiKey?)null);

        // Act
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.RevokeAsync(apiKeyId));

        // Assert
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RevokeAsync_ShouldBeIdempotent()
    {
        // Arrange
        var apiKeyId = Guid.NewGuid();
        var apiKey = CreateApiKey();

        apiKey.Revoke();

        var originalRevokedAt = apiKey.RevokedAt;

        _apiKeyRepository
            .Setup(repository => repository.GetByIdAsync(
                apiKeyId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);

        // Act
        await _sut.RevokeAsync(apiKeyId);

        // Assert
        Assert.Equal(originalRevokedAt, apiKey.RevokedAt);
        Assert.False(apiKey.IsActive);

        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RevokeAsync_ShouldThrowValidationException_WhenApiKeyIdIsEmpty()
    {
        // Act
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.RevokeAsync(Guid.Empty));

        // Assert
        _apiKeyRepository.Verify(
            repository => repository.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion

    private void SetupActiveAccount(Account account)
    {
        _accountRepository
            .Setup(repository => repository.GetByIdAsync(
                account.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);
    }

    private static Account CreateActiveAccount()
    {
        return new Account("Test Account");
    }

    private static ApiKey CreateApiKey()
    {
        return new ApiKey(
            Guid.NewGuid(),
            "EXPECTED_HASH");
    }
}

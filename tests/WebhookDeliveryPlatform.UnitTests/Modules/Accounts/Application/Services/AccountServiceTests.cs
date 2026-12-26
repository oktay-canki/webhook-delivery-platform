
using Moq;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Application;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Exceptions;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Services;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Enums;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Accounts.Application.Services;

public class AccountServiceTests
{
    private readonly Mock<IAccountRepository> _accountRepositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    private readonly AccountService _sut;

    public AccountServiceTests()
    {
        _sut = new AccountService(
            _accountRepositoryMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task ExistsAsync_WhenAccountExists_ReturnsTrue()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var account = new Account("Test Account");

        _accountRepositoryMock
            .Setup(x => x.GetByIdAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _sut.ExistsAsync(accountId);

        // Assert
        Assert.True(result);

        _accountRepositoryMock.Verify(
            x => x.GetByIdAsync(accountId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExistsAsync_WhenAccountDoesNotExist_ReturnsFalse()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _accountRepositoryMock
            .Setup(x => x.GetByIdAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Account?)null);

        // Act
        var result = await _sut.ExistsAsync(accountId);

        // Assert
        Assert.False(result);

        _accountRepositoryMock.Verify(
            x => x.GetByIdAsync(accountId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenAccountExists_ReturnsMappedDto()
    {
        // Arrange
        var account = new Account("Test Account");

        _accountRepositoryMock
            .Setup(x => x.GetByIdAsync(account.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _sut.GetByIdAsync(account.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(account.Id, result.Id);
        Assert.Equal(account.Name, result.Name);
        Assert.Equal(account.Status, result.Status);

        _accountRepositoryMock.Verify(
            x => x.GetByIdAsync(account.Id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenAccountDoesNotExist_ReturnsNull()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _accountRepositoryMock
            .Setup(x => x.GetByIdAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Account?)null);

        // Act
        var result = await _sut.GetByIdAsync(accountId);

        // Assert
        Assert.Null(result);

        _accountRepositoryMock.Verify(
            x => x.GetByIdAsync(accountId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithValidName_AddsAccountAndSavesChanges()
    {
        // Arrange
        var name = "Test Account";
        Account? addedAccount = null;

        _accountRepositoryMock
            .Setup(x => x.AddAsync(
                It.IsAny<Account>(),
                It.IsAny<CancellationToken>()))
            .Callback<Account, CancellationToken>((account, _) =>
                addedAccount = account)
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _sut.CreateAsync(name);

        // Assert
        Assert.NotNull(addedAccount);
        Assert.Equal(addedAccount.Id, result.Id);
        Assert.Equal(name, result.Name);
        Assert.Equal(AccountStatus.Active, result.Status);

        _accountRepositoryMock.Verify(
            x => x.AddAsync(
                It.IsAny<Account>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeactivateAsync_WhenAccountExists_DeactivatesAccount()
    {
        // Arrange
        var account = new Account("Test Account");

        _accountRepositoryMock
            .Setup(x => x.GetByIdAsync(account.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        await _sut.DeactivateAsync(account.Id);

        // Assert
        Assert.Equal(AccountStatus.Inactive, account.Status);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeactivateAsync_WhenAccountDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        var accountId = Guid.NewGuid();

        _accountRepositoryMock
            .Setup(x => x.GetByIdAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Account?)null);

        // Act
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.DeactivateAsync(accountId));

        // Assert
        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeactivateAsync_WhenAccountIsAlreadyInactive_RemainsInactive()
    {
        // Arrange
        var account = new Account("Test Account");
        account.Deactivate();

        _accountRepositoryMock
            .Setup(x => x.GetByIdAsync(account.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        await _sut.DeactivateAsync(account.Id);

        // Assert
        Assert.Equal(AccountStatus.Inactive, account.Status);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeactivateAsync_PassesCancellationTokenToDependencies()
    {
        // Arrange
        var account = new Account("Test Account");
        using var cts = new CancellationTokenSource();

        _accountRepositoryMock
            .Setup(x => x.GetByIdAsync(account.Id, cts.Token))
            .ReturnsAsync(account);

        // Act
        await _sut.DeactivateAsync(account.Id, cts.Token);

        // Assert
        _accountRepositoryMock.Verify(
            x => x.GetByIdAsync(account.Id, cts.Token),
            Times.Once);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(cts.Token),
            Times.Once);
    }
}

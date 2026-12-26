using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Enums;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Accounts.Domain.Entities;

public class AccountTests
{
    [Fact]
    public void Constructor_WithValidName_CreatesActiveAccount()
    {
        // Arrange
        var name = "  Test Account  ";
        var beforeCreation = DateTimeOffset.UtcNow;

        // Act
        var account = new Account(name);

        var afterCreation = DateTimeOffset.UtcNow;

        // Assert
        Assert.NotEqual(Guid.Empty, account.Id);
        Assert.Equal("Test Account", account.Name);
        Assert.Equal(AccountStatus.Active, account.Status);
        Assert.InRange(account.CreatedAt, beforeCreation, afterCreation);
    }

    [Fact]
    public void Constructor_WithNullName_ThrowsArgumentException()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new Account(null!));

        // Assert
        Assert.Equal("name", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void Constructor_WithEmptyOrWhitespaceName_ThrowsArgumentException(
        string name)
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new Account(name));

        // Assert
        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void Deactivate_WhenActive_SetsStatusToInactive()
    {
        // Arrange
        var account = new Account("Test Account");

        // Act
        account.Deactivate();

        // Assert
        Assert.Equal(AccountStatus.Inactive, account.Status);
    }

    [Fact]
    public void Activate_WhenInactive_SetsStatusToActive()
    {
        // Arrange
        var account = new Account("Test Account");
        account.Deactivate();

        // Act
        account.Activate();

        // Assert
        Assert.Equal(AccountStatus.Active, account.Status);
    }
}

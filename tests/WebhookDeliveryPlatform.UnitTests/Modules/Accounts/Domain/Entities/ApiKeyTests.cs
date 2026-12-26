
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Accounts.Domain.Entities;

public class ApiKeyTests
{
    [Fact]
    public void Constructor_WithValidValues_CreatesActiveApiKey()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var keyHash = "hashed-api-key";
        var beforeCreation = DateTimeOffset.UtcNow;

        // Act
        var apiKey = new ApiKey(accountId, keyHash);

        var afterCreation = DateTimeOffset.UtcNow;

        // Assert
        Assert.NotEqual(Guid.Empty, apiKey.Id);
        Assert.Equal(accountId, apiKey.AccountId);
        Assert.Equal(keyHash, apiKey.KeyHash);
        Assert.InRange(apiKey.CreatedAt, beforeCreation, afterCreation);
        Assert.Null(apiKey.RevokedAt);
        Assert.True(apiKey.IsActive);
    }

    [Fact]
    public void Constructor_WithEmptyAccountId_ThrowsArgumentException()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new ApiKey(Guid.Empty, "hashed-api-key"));

        // Assert
        Assert.Equal("accountId", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Constructor_WithEmptyKeyHash_ThrowsArgumentException(
        string? keyHash)
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new ApiKey(Guid.NewGuid(), keyHash!));

        // Assert
        Assert.Equal("keyHash", exception.ParamName);
    }

    [Fact]
    public void Revoke_WhenActive_SetsRevokedAt()
    {
        // Arrange
        var apiKey = new ApiKey(Guid.NewGuid(), "hashed-api-key");
        var beforeRevocation = DateTimeOffset.UtcNow;

        // Act
        apiKey.Revoke();

        var afterRevocation = DateTimeOffset.UtcNow;

        // Assert
        Assert.NotNull(apiKey.RevokedAt);
        Assert.InRange(apiKey.RevokedAt.Value, beforeRevocation, afterRevocation);
        Assert.False(apiKey.IsActive);
    }

    [Fact]
    public void Revoke_WhenAlreadyRevoked_PreservesOriginalRevokedAt()
    {
        // Arrange
        var apiKey = new ApiKey(Guid.NewGuid(), "hashed-api-key");
        apiKey.Revoke();

        var originalRevokedAt = apiKey.RevokedAt;

        // Act
        apiKey.Revoke();

        // Assert
        Assert.Equal(originalRevokedAt, apiKey.RevokedAt);
        Assert.False(apiKey.IsActive);
    }
}

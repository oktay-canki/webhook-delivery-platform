
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.Enums;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.ValueObjects;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Endpoints.Domain.Entities;

public class EndpointTests
{
    private static Endpoint CreateEndpoint()
    {
        return new Endpoint(
            Guid.NewGuid(),
            new EndpointUrl("https://example.com/webhook"),
            "encrypted-secret");
    }

    [Fact]
    public void Constructor_WithValidArguments_CreatesActiveEndpoint()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var url = new EndpointUrl("https://example.com/webhook");
        var encryptedSecret = "encrypted-secret";
        var beforeCreation = DateTimeOffset.UtcNow;

        // Act
        var endpoint = new Endpoint(accountId, url, encryptedSecret);

        var afterCreation = DateTimeOffset.UtcNow;

        // Assert
        Assert.NotEqual(Guid.Empty, endpoint.Id);
        Assert.Equal(accountId, endpoint.AccountId);
        Assert.Equal(url, endpoint.Url);
        Assert.Equal(EndpointStatus.Active, endpoint.Status);
        Assert.Equal(encryptedSecret, endpoint.EncryptedSigningSecret);
        Assert.InRange(endpoint.CreatedAt, beforeCreation, afterCreation);
        Assert.Equal(endpoint.CreatedAt, endpoint.UpdatedAt);
        Assert.Null(endpoint.DeletedAt);
        Assert.True(endpoint.IsActive);
        Assert.False(endpoint.IsDeleted);
    }

    [Fact]
    public void Constructor_WithEmptyAccountId_ThrowsArgumentException()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new Endpoint(
                Guid.Empty,
                new EndpointUrl("https://example.com"),
                "encrypted-secret"));

        // Assert
        Assert.Equal("accountId", exception.ParamName);
    }

    [Fact]
    public void Constructor_WithNullUrl_ThrowsArgumentNullException()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new Endpoint(
                Guid.NewGuid(),
                null!,
                "encrypted-secret"));

        // Assert
        Assert.Equal("url", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Constructor_WithEmptyOrWhitespaceSecret_ThrowsArgumentException(
        string encryptedSecret)
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new Endpoint(
                Guid.NewGuid(),
                new EndpointUrl("https://example.com"),
                encryptedSecret));

        // Assert
        Assert.Equal("encryptedSigningSecret", exception.ParamName);
    }

    [Fact]
    public void Deactivate_WhenActive_SetsStatusToInactive()
    {
        // Arrange
        var endpoint = CreateEndpoint();

        // Act
        endpoint.Deactivate();

        // Assert
        Assert.Equal(EndpointStatus.Inactive, endpoint.Status);
        Assert.False(endpoint.IsActive);
    }

    [Fact]
    public void Activate_WhenInactive_SetsStatusToActive()
    {
        // Arrange
        var endpoint = CreateEndpoint();
        endpoint.Deactivate();

        // Act
        endpoint.Activate();

        // Assert
        Assert.Equal(EndpointStatus.Active, endpoint.Status);
        Assert.True(endpoint.IsActive);
    }

    [Fact]
    public void Activate_WhenAlreadyActive_ThrowsInvalidOperationException()
    {
        // Arrange
        var endpoint = CreateEndpoint();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => endpoint.Activate());
    }

    [Fact]
    public void Deactivate_WhenAlreadyInactive_ThrowsInvalidOperationException()
    {
        // Arrange
        var endpoint = CreateEndpoint();
        endpoint.Deactivate();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => endpoint.Deactivate());
    }

    [Fact]
    public void UpdateUrl_WithValidUrl_UpdatesUrlWithoutChangingSecret()
    {
        // Arrange
        var endpoint = CreateEndpoint();
        var newUrl = new EndpointUrl("https://new-example.com/webhook");
        var originalSecret = endpoint.EncryptedSigningSecret;

        // Act
        endpoint.UpdateUrl(newUrl);

        // Assert
        Assert.Equal(newUrl, endpoint.Url);
        Assert.Equal(originalSecret, endpoint.EncryptedSigningSecret);
    }

    [Fact]
    public void Delete_WhenNotDeleted_SetsDeletedAt()
    {
        // Arrange
        var endpoint = CreateEndpoint();
        var beforeDeletion = DateTimeOffset.UtcNow;

        // Act
        endpoint.Delete();

        var afterDeletion = DateTimeOffset.UtcNow;

        // Assert
        Assert.NotNull(endpoint.DeletedAt);
        Assert.InRange(endpoint.DeletedAt.Value, beforeDeletion, afterDeletion);
        Assert.True(endpoint.IsDeleted);
        Assert.False(endpoint.IsActive);
        Assert.Equal(EndpointStatus.Active, endpoint.Status);
    }

    [Fact]
    public void Delete_WhenAlreadyDeleted_ThrowsInvalidOperationException()
    {
        // Arrange
        var endpoint = CreateEndpoint();
        endpoint.Delete();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => endpoint.Delete());
    }

    [Fact]
    public void UpdateUrl_WhenDeleted_ThrowsInvalidOperationException()
    {
        // Arrange
        var endpoint = CreateEndpoint();
        endpoint.Delete();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => endpoint.UpdateUrl(
                new EndpointUrl("https://new-example.com")));
    }

    [Fact]
    public void Activate_WhenDeleted_ThrowsInvalidOperationException()
    {
        // Arrange
        var endpoint = CreateEndpoint();
        endpoint.Deactivate();
        endpoint.Delete();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => endpoint.Activate());
    }

    [Fact]
    public void Deactivate_WhenDeleted_ThrowsInvalidOperationException()
    {
        // Arrange
        var endpoint = CreateEndpoint();
        endpoint.Delete();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => endpoint.Deactivate());
    }
}

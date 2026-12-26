using WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Security;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Accounts.Infrastructure.Security;

public sealed class ApiKeyHasherTests
{
    private readonly ApiKeyHasher _sut = new();

    [Fact]
    public void Hash_ShouldReturnConsistentHashForSameInput()
    {
        // Arrange
        const string apiKey = "wdp_test-api-key";

        // Act
        var firstHash = _sut.Hash(apiKey);
        var secondHash = _sut.Hash(apiKey);

        // Assert
        Assert.Equal(firstHash, secondHash);
    }

    [Fact]
    public void Hash_ShouldReturnDifferentHashesForDifferentInputs()
    {
        // Arrange
        const string firstApiKey = "wdp_first-api-key";
        const string secondApiKey = "wdp_second-api-key";

        // Act
        var firstHash = _sut.Hash(firstApiKey);
        var secondHash = _sut.Hash(secondApiKey);

        // Assert
        Assert.NotEqual(firstHash, secondHash);
    }

    [Fact]
    public void Hash_ShouldReturnExpectedHashLength()
    {
        // Arrange
        const string apiKey = "wdp_test-api-key";

        // Act
        var hash = _sut.Hash(apiKey);

        // Assert
        Assert.Equal(64, hash.Length);
    }

    [Fact]
    public void Hash_ShouldReturnExpectedHash()
    {
        // Arrange
        const string apiKey = "abc";
        const string expectedHash =
            "BA7816BF8F01CFEA414140DE5DAE2223" +
            "B00361A396177A9CB410FF61F20015AD";

        // Act
        var hash = _sut.Hash(apiKey);

        // Assert
        Assert.Equal(expectedHash, hash);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Hash_ShouldThrowArgumentException_WhenInputIsNullOrWhitespace(
        string? apiKey)
    {
        // Act & Assert
        Assert.ThrowsAny<ArgumentException>(() => _sut.Hash(apiKey!));
    }
}

using WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Security;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Accounts.Infrastructure.Security;

public sealed class ApiKeyGeneratorTests
{
    private readonly ApiKeyGenerator _sut = new();

    [Fact]
    public void Generate_ShouldReturnKeyWithExpectedPrefix()
    {
        // Act
        var apiKey = _sut.Generate();

        // Assert
        Assert.StartsWith("wdp_", apiKey);
    }

    [Fact]
    public void Generate_ShouldReturnKeyWithValidBase64UrlEncoding()
    {
        // Act
        var apiKey = _sut.Generate();

        var encodedKey = apiKey["wdp_".Length..];

        // Assert
        Assert.Matches("^[A-Za-z0-9_-]+$", encodedKey);
    }

    [Fact]
    public void Generate_ShouldGenerateUniqueKeys()
    {
        // Act
        var generatedKeys = Enumerable.Range(0, 100)
            .Select(_ => _sut.Generate())
            .ToList();

        // Assert
        Assert.Equal(
            generatedKeys.Count,
            generatedKeys.Distinct().Count());
    }

    [Fact]
    public void Generate_ShouldReturnKeyWithExpectedLength()
    {
        // Act
        var apiKey = _sut.Generate();

        // Assert
        Assert.Equal(47, apiKey.Length);
        Assert.Equal(43, apiKey["wdp_".Length..].Length);
    }
}

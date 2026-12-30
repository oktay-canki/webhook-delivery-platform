
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Security;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Endpoints.Infrastructure.Security;

public sealed class EndpointSecretProtectorTests : IDisposable
{
    private readonly string _keyDirectory;

    public EndpointSecretProtectorTests()
    {
        _keyDirectory = Path.Combine(
            Path.GetTempPath(),
            "WebhookDeliveryPlatform.Tests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_keyDirectory);
    }

    [Fact]
    public void Protect_WhenGivenPlaintext_ReturnsProtectedValue()
    {
        using var serviceProvider = CreateServiceProvider();

        var protector = CreateProtector(serviceProvider);
        const string plaintext = "test-signing-secret";

        var protectedValue = protector.Protect(plaintext);

        Assert.NotEqual(plaintext, protectedValue);
        Assert.False(string.IsNullOrWhiteSpace(protectedValue));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Protect_WhenGivenEmptyPlaintext_ThrowsArgumentException(
        string plaintext)
    {
        using var serviceProvider = CreateServiceProvider();

        var protector = CreateProtector(serviceProvider);

        Assert.Throws<ArgumentException>(
            () => protector.Protect(plaintext));
    }

    [Fact]
    public void Unprotect_WhenGivenProtectedValue_ReturnsOriginalPlaintext()
    {
        using var serviceProvider = CreateServiceProvider();

        var protector = CreateProtector(serviceProvider);
        const string plaintext = "test-signing-secret";

        var protectedValue = protector.Protect(plaintext);

        var result = protector.Unprotect(protectedValue);

        Assert.Equal(plaintext, result);
    }

    [Fact]
    public void Unprotect_WhenGivenInvalidProtectedValue_ThrowsCryptographicException()
    {
        using var serviceProvider = CreateServiceProvider();

        var protector = CreateProtector(serviceProvider);

        Assert.Throws<CryptographicException>(
            () => protector.Unprotect("invalid-protected-value"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Unprotect_WhenGivenEmptyProtectedValue_ThrowsArgumentException(
        string protectedValue)
    {
        using var serviceProvider = CreateServiceProvider();

        var protector = CreateProtector(serviceProvider);

        Assert.Throws<ArgumentException>(
            () => protector.Unprotect(protectedValue));
    }

    [Fact]
    public void Unprotect_WhenUsingDifferentProtectorInstanceWithSameKeyRing_ReturnsOriginalPlaintext()
    {
        const string plaintext = "test-signing-secret";

        string protectedValue;

        using (var firstServiceProvider = CreateServiceProvider())
        {
            var firstProtector = CreateProtector(firstServiceProvider);

            protectedValue = firstProtector.Protect(plaintext);
        }

        using var secondServiceProvider = CreateServiceProvider();

        var secondProtector = CreateProtector(secondServiceProvider);

        var result = secondProtector.Unprotect(protectedValue);

        Assert.Equal(plaintext, result);
    }

    private ServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();

        services
            .AddDataProtection()
            .SetApplicationName("WebhookDeliveryPlatform.Tests")
            .PersistKeysToFileSystem(new DirectoryInfo(_keyDirectory));

        return services.BuildServiceProvider();
    }

    private static EndpointSecretProtector CreateProtector(
        IServiceProvider serviceProvider)
    {
        var provider = serviceProvider
            .GetRequiredService<IDataProtectionProvider>();

        return new EndpointSecretProtector(provider);
    }

    public void Dispose()
    {
        if (Directory.Exists(_keyDirectory))
            Directory.Delete(_keyDirectory, recursive: true);
    }
}

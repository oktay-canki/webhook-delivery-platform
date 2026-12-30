
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Security;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Endpoints.Infrastructure.Security;

public sealed class EndpointSigningSecretGeneratorTests
{
    private readonly EndpointSigningSecretGenerator _generator = new();

    [Fact]
    public void Generate_ReturnsNonEmptySecret()
    {
        var secret = _generator.Generate();

        Assert.False(string.IsNullOrWhiteSpace(secret));
    }

    [Fact]
    public void Generate_Returns43CharacterBase64UrlString()
    {
        var secret = _generator.Generate();

        Assert.Equal(43, secret.Length);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", secret);
    }

    [Fact]
    public void Generate_Returns32Bytes_WhenDecoded()
    {
        var secret = _generator.Generate();

        var base64 = secret
            .Replace('-', '+')
            .Replace('_', '/');

        var decoded = Convert.FromBase64String(
            base64 + "=");

        Assert.Equal(32, decoded.Length);
    }

    [Fact]
    public void Generate_ProducesUniqueSecrets()
    {
        const int count = 1_000;

        var secrets = Enumerable.Range(0, count)
            .Select(_ => _generator.Generate())
            .ToArray();

        Assert.Equal(count, secrets.Distinct().Count());
    }
}

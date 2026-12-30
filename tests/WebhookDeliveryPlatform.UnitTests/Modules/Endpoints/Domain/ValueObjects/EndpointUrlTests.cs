
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.ValueObjects;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Endpoints.Domain.ValueObjects;

public sealed class EndpointUrlTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Constructor_WhenValueIsEmpty_ThrowsArgumentException(string value)
    {
        Assert.Throws<ArgumentException>(() => new EndpointUrl(value));
    }

    [Theory]
    [InlineData("example.com")]
    [InlineData("/webhooks")]
    [InlineData("https://")]
    public void Constructor_WhenUrlIsNotAbsolute_ThrowsArgumentException(string value)
    {
        Assert.Throws<ArgumentException>(() => new EndpointUrl(value));
    }

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("ftp://example.com")]
    public void Constructor_WhenSchemeIsNotHttps_ThrowsArgumentException(string value)
    {
        Assert.Throws<ArgumentException>(() => new EndpointUrl(value));
    }

    [Theory]
    [InlineData("https://user:password@example.com/webhook")]
    [InlineData("https://user@example.com/webhook")]
    public void Constructor_WhenUrlContainsCredentials_ThrowsArgumentException(string value)
    {
        Assert.Throws<ArgumentException>(() => new EndpointUrl(value));
    }

    [Fact]
    public void Constructor_WhenUrlContainsFragment_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => new EndpointUrl("https://example.com/webhook#section"));
    }

    [Fact]
    public void Constructor_TrimsWhitespaceAndNormalizesUrl()
    {
        var endpointUrl = new EndpointUrl("  https://example.com/webhook  ");

        Assert.Equal("https://example.com/webhook", endpointUrl.Value);
    }

    [Fact]
    public void ToString_ReturnsUrlValue()
    {
        var endpointUrl = new EndpointUrl("https://example.com/webhook");

        Assert.Equal(endpointUrl.Value, endpointUrl.ToString());
    }
}

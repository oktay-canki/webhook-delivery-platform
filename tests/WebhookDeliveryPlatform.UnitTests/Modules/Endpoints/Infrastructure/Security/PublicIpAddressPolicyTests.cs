using System.Net;

using WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Security;
namespace WebhookDeliveryPlatform.UnitTests.Modules.Endpoints.Infrastructure.Security;

public class PublicIpAddressPolicyTests
{
    [Theory]
    [InlineData("1.1.1.1")]
    [InlineData("8.8.8.8")]
    [InlineData("93.184.216.34")]
    public void IsPublic_WhenAddressIsPublicIpv4_ReturnsTrue(string value)
    {
        var address = IPAddress.Parse(value);

        var result = PublicIpAddressPolicy.IsPublic(address);

        Assert.True(result);
    }

    [Theory]
    [InlineData("0.0.0.0")]
    [InlineData("10.0.0.1")]
    [InlineData("100.64.0.1")]
    [InlineData("127.0.0.1")]
    [InlineData("169.254.1.1")]
    [InlineData("172.16.0.1")]
    [InlineData("192.0.0.1")]
    [InlineData("192.0.2.1")]
    [InlineData("192.168.1.1")]
    [InlineData("198.18.0.1")]
    [InlineData("198.51.100.1")]
    [InlineData("203.0.113.1")]
    [InlineData("224.0.0.1")]
    [InlineData("240.0.0.1")]
    public void IsPublic_WhenAddressIsBlockedIpv4_ReturnsFalse(string value)
    {
        var address = IPAddress.Parse(value);

        var result = PublicIpAddressPolicy.IsPublic(address);

        Assert.False(result);
    }

    [Theory]
    [InlineData("2606:4700:4700::1111")]
    [InlineData("2001:4860:4860::8888")]
    public void IsPublic_WhenAddressIsPublicIpv6_ReturnsTrue(string value)
    {
        var address = IPAddress.Parse(value);

        var result = PublicIpAddressPolicy.IsPublic(address);

        Assert.True(result);
    }

    [Theory]
    [InlineData("::")]
    [InlineData("::1")]
    [InlineData("fc00::1")]
    [InlineData("fe80::1")]
    [InlineData("ff02::1")]
    [InlineData("2001:db8::1")]
    [InlineData("2001::1")]
    [InlineData("2002::1")]
    [InlineData("3fff::1")]
    [InlineData("64:ff9b:1::1")]
    public void IsPublic_WhenAddressIsBlockedIpv6_ReturnsFalse(string value)
    {
        var address = IPAddress.Parse(value);

        var result = PublicIpAddressPolicy.IsPublic(address);

        Assert.False(result);
    }

    [Theory]
    [InlineData("::ffff:10.0.0.1")]
    [InlineData("::ffff:127.0.0.1")]
    [InlineData("::ffff:169.254.1.1")]
    [InlineData("::ffff:192.168.1.1")]
    public void IsPublic_WhenAddressIsMappedPrivateIpv4_ReturnsFalse(string value)
    {
        var address = IPAddress.Parse(value);

        var result = PublicIpAddressPolicy.IsPublic(address);

        Assert.False(result);
    }

    [Fact]
    public void IsPublic_WhenAddressIsMappedPublicIpv4_ReturnsTrue()
    {
        var address = IPAddress.Parse("::ffff:8.8.8.8");

        var result = PublicIpAddressPolicy.IsPublic(address);

        Assert.True(result);
    }

    [Fact]
    public void IsPublic_WhenAddressIsNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => PublicIpAddressPolicy.IsPublic(null!));
    }
}

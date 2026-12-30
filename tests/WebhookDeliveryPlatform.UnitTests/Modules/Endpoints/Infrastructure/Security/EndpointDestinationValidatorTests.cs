using System.Net;
using System.Net.Sockets;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.ValueObjects;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Security;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Endpoints.Infrastructure.Security;

public class EndpointDestinationValidatorTests
{
    [Fact]
    public async Task ValidateAsync_WhenHostnameResolvesToPublicIpv4_CompletesSuccessfully()
    {
        var validator = CreateValidator(IPAddress.Parse("8.8.8.8"));

        await validator.ValidateAsync(CreateUrl());
    }

    [Fact]
    public async Task ValidateAsync_WhenHostnameResolvesToPublicIpv6_CompletesSuccessfully()
    {
        var validator = CreateValidator(IPAddress.Parse("2606:4700:4700::1111"));

        await validator.ValidateAsync(CreateUrl());
    }

    [Fact]
    public async Task ValidateAsync_WhenHostnameResolvesToMixedPublicAndPrivateAddresses_ThrowsArgumentException()
    {
        var validator = CreateValidator(
            IPAddress.Parse("8.8.8.8"),
            IPAddress.Parse("192.168.1.1"));

        await Assert.ThrowsAsync<ArgumentException>(
            () => validator.ValidateAsync(CreateUrl()));
    }

    [Fact]
    public async Task ValidateAsync_WhenHostnameResolvesToNoAddresses_ThrowsArgumentException()
    {
        var validator = CreateValidator([]);

        await Assert.ThrowsAsync<ArgumentException>(
            () => validator.ValidateAsync(CreateUrl()));
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("sub.localhost")]
    [InlineData("internal")]
    [InlineData("intranet")]
    [InlineData("server.local")]
    [InlineData("server.internal")]
    [InlineData("server.home.arpa")]
    [InlineData("server.test")]
    [InlineData("server.example")]
    [InlineData("server.invalid")]
    [InlineData("server.onion")]
    public async Task ValidateAsync_WhenHostnameIsBlocked_ThrowsArgumentException(string host)
    {
        var validator = CreateValidator(IPAddress.Parse("8.8.8.8"));
        var url = new EndpointUrl($"https://{host}/webhook");

        await Assert.ThrowsAsync<ArgumentException>(
            () => validator.ValidateAsync(url));
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.0.0.1")]
    [InlineData("169.254.169.254")]
    [InlineData("192.168.1.1")]
    [InlineData("::1")]
    [InlineData("fe80::1")]
    public async Task ValidateAsync_WhenUrlContainsBlockedIpAddress_ThrowsArgumentException(string host)
    {
        var validator = CreateValidator();
        var formattedHost = host.Contains(':') ? $"[{host}]" : host;
        var url = new EndpointUrl($"https://{formattedHost}/webhook");

        await Assert.ThrowsAsync<ArgumentException>(
            () => validator.ValidateAsync(url));
    }

    [Fact]
    public async Task ValidateAsync_WhenUrlContainsPublicIpAddress_CompletesSuccessfully()
    {
        var validator = CreateValidator();
        var url = new EndpointUrl("https://8.8.8.8/webhook");

        await validator.ValidateAsync(url);
    }

    [Fact]
    public async Task ValidateAsync_WhenDnsResolutionFails_ThrowsInvalidOperationException()
    {
        var resolver = new FakeEndpointDnsResolver(
            (_, _) => throw new SocketException());

        var validator = CreateValidator(resolver);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => validator.ValidateAsync(CreateUrl()));

        Assert.IsType<SocketException>(exception.InnerException);
    }

    [Fact]
    public async Task ValidateAsync_WhenDnsResolutionTimesOut_ThrowsInvalidOperationException()
    {
        var resolver = new FakeEndpointDnsResolver(
            (_, _) => new TaskCompletionSource<IPAddress[]>().Task);

        var validator = new EndpointDestinationValidator(
            resolver,
            TimeSpan.FromMilliseconds(50));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => validator.ValidateAsync(CreateUrl()));

        Assert.IsType<TimeoutException>(exception.InnerException);
    }

    [Fact]
    public async Task ValidateAsync_WhenCancellationIsRequested_PropagatesOperationCanceledException()
    {
        var resolver = new FakeEndpointDnsResolver(
            async (_, cancellationToken) =>
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
                return [];
            });

        var validator = CreateValidator(resolver);

        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => validator.ValidateAsync(
                CreateUrl(),
                cancellationTokenSource.Token));
    }

    [Fact]
    public async Task ValidateAsync_WhenCancellationOccursDuringDnsResolution_PropagatesOperationCanceledException()
    {
        var resolutionStarted = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var resolver = new FakeEndpointDnsResolver(
            async (_, cancellationToken) =>
            {
                resolutionStarted.SetResult();

                await Task.Delay(Timeout.Infinite, cancellationToken);

                return [];
            });

        var validator = new EndpointDestinationValidator(
            resolver,
            TimeSpan.FromSeconds(10));

        using var cancellationTokenSource = new CancellationTokenSource();

        var validationTask = validator.ValidateAsync(
            CreateUrl(),
            cancellationTokenSource.Token);

        await resolutionStarted.Task;
        await cancellationTokenSource.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => validationTask);
    }

    [Fact]
    public async Task ValidateAsync_WhenHostnameIsValid_ResolvesNormalizedHostname()
    {
        string? resolvedHost = null;

        var resolver = new FakeEndpointDnsResolver(
            (host, _) =>
            {
                resolvedHost = host;

                return Task.FromResult(
                    new[] { IPAddress.Parse("8.8.8.8") });
            });

        var validator = CreateValidator(resolver);

        await validator.ValidateAsync(
            new EndpointUrl("https://EXAMPLE.COM./webhook"));

        Assert.Equal("example.com", resolvedHost);
    }

    private static EndpointDestinationValidator CreateValidator(
        params IPAddress[] addresses)
    {
        return CreateValidator(
            new FakeEndpointDnsResolver(
                (_, _) => Task.FromResult(addresses)));
    }

    private static EndpointDestinationValidator CreateValidator(
        IEndpointDnsResolver resolver)
    {
        return new EndpointDestinationValidator(resolver);
    }

    private static EndpointUrl CreateUrl()
    {
        return new EndpointUrl("https://webhook.example.com/events");
    }

    private sealed class FakeEndpointDnsResolver(
        Func<string, CancellationToken, Task<IPAddress[]>> resolve)
        : IEndpointDnsResolver
    {
        public Task<IPAddress[]> ResolveAsync(
            string host,
            CancellationToken cancellationToken)
        {
            return resolve(host, cancellationToken);
        }
    }
}

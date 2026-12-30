using System.Net;
using System.Net.Sockets;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.ValueObjects;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Security;

internal sealed class EndpointDestinationValidator : IEndpointDestinationValidator
{
    private readonly TimeSpan _dnsTimeout;

    public EndpointDestinationValidator(
        IEndpointDnsResolver dnsResolver,
        TimeSpan? dnsTimeout = null)
    {
        _dnsResolver = dnsResolver;
        _dnsTimeout = dnsTimeout ?? TimeSpan.FromSeconds(5);
    }

    private readonly IEndpointDnsResolver _dnsResolver;

    public EndpointDestinationValidator(IEndpointDnsResolver dnsResolver)
    {
        _dnsResolver = dnsResolver;
    }

    private static readonly string[] _blockedHostSuffixes =
    [
        ".localhost",
        ".local",
        ".internal",
        ".home.arpa",
        ".test",
        ".example",
        ".invalid",
        ".onion"
    ];

    public async Task ValidateAsync(
        EndpointUrl url,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(url);

        var uri = new Uri(url.Value, UriKind.Absolute);
        var host = uri.Host;

        if (host.Contains('%'))
            throw new ArgumentException("IP zone identifiers are not allowed.", nameof(url));

        if (uri.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6)
        {
            var ipText = host.Trim('[', ']');

            if (!IPAddress.TryParse(ipText, out var address) ||
                !PublicIpAddressPolicy.IsPublic(address))
            {
                throw new ArgumentException(
                    "The endpoint destination must use a public IP address.",
                    nameof(url));
            }

            return;
        }

        if (uri.HostNameType != UriHostNameType.Dns)
            throw new ArgumentException("Invalid endpoint hostname.", nameof(url));

        host = uri.IdnHost.TrimEnd('.');

        ValidateHostname(host, url);

        IPAddress[] addresses;

        try
        {
            addresses = await _dnsResolver
                .ResolveAsync(host, cancellationToken)
                .WaitAsync(_dnsTimeout, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TimeoutException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();

            throw new InvalidOperationException(
                "The endpoint hostname could not be resolved safely.",
                exception);
        }
        catch (SocketException exception)
        {
            throw new InvalidOperationException(
                "The endpoint hostname could not be resolved safely.",
                exception);
        }

        if (addresses.Length == 0 ||
            addresses.Any(address => !PublicIpAddressPolicy.IsPublic(address)))
        {
            throw new ArgumentException(
                "The endpoint hostname must resolve exclusively to public IP addresses.",
                nameof(url));
        }
    }

    private static void ValidateHostname(string host, EndpointUrl url)
    {
        if (string.IsNullOrWhiteSpace(host) ||
            !host.Contains('.') ||
            host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
            _blockedHostSuffixes.Any(suffix =>
                host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException(
                "The endpoint hostname is not allowed.",
                nameof(url));
        }

        // Reject legacy numeric IPv4 representations that may be interpreted
        // differently by URI parsers or operating-system resolvers.
        if (host.Any(char.IsDigit) &&
            host.All(character =>
                char.IsAsciiHexDigit(character) ||
                character is '.' or 'x' or 'X'))
        {
            throw new ArgumentException(
                "Non-standard IP address representations are not allowed.",
                nameof(url));
        }
    }
}

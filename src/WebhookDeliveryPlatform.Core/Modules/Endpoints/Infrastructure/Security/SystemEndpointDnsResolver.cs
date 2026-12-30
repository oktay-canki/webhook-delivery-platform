using System.Net;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Security;

internal sealed class SystemEndpointDnsResolver : IEndpointDnsResolver
{
    public Task<IPAddress[]> ResolveAsync(
        string host,
        CancellationToken cancellationToken)
    {
        return Dns.GetHostAddressesAsync(host, cancellationToken);
    }
}

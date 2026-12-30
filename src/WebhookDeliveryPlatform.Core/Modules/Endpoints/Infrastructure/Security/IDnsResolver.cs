using System.Net;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Security;

internal interface IEndpointDnsResolver
{
    Task<IPAddress[]> ResolveAsync(
        string host,
        CancellationToken cancellationToken);
}

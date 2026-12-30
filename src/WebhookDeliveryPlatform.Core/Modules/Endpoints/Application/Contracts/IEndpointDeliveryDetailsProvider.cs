using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.DTOs;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;

public interface IEndpointDeliveryDetailsProvider
{
    Task<EndpointDeliveryDetails?> GetForDeliveryAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default);
}

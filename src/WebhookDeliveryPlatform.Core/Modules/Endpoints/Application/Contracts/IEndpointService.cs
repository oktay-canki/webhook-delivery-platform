using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.DTOs;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;

public interface IEndpointService
{
    Task<EndpointDto?> GetByIdAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default
    );
}

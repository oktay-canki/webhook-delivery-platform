using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.Entities;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;

public interface IEndpointRepository
{
    Task<Endpoint?> GetByIdAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Endpoint endpoint,
        CancellationToken cancellationToken = default);
}

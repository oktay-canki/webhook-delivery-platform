using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.DTOs;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Services;

public interface IEndpointService
{
    Task<EndpointDto?> GetByIdAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default);

    Task<CreateEndpointResultDto> CreateAsync(
        Guid accountId,
        string url,
        CancellationToken cancellationToken = default);

    Task<EndpointDto> UpdateUrlAsync(
        Guid accountId,
        Guid endpointId,
        string url,
        CancellationToken cancellationToken = default);

    Task ActivateAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default);
}

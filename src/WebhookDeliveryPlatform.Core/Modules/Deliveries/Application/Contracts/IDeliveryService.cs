using WebhookDeliveryPlatform.Core.Modules.Deliveries.Application.DTOs;

namespace WebhookDeliveryPlatform.Core.Modules.Deliveries.Application.Contracts;

public interface IDeliveryService
{
    Task<DeliveryDto?> GetByIdAsync(
        Guid accountId,
        Guid deliveryId,
        CancellationToken cancellationToken = default);

    Task CreateAsync(
        CreateDeliveryRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ReplayDeliveryResultDto> ReplayAsync(
        Guid accountId,
        Guid deliveryId,
        CancellationToken cancellationToken = default);
}

using WebhookDeliveryPlatform.Core.Modules.Events.Application.DTOs;

namespace WebhookDeliveryPlatform.Core.Modules.Events.Application.Contracts;

public interface IEventService
{
    Task<EventDto> IngestAsync(
        Guid accountId,
        IngestEventRequestDto request,
        CancellationToken cancellationToken = default);
}

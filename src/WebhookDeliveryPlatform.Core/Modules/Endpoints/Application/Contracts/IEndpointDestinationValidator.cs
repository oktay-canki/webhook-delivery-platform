using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.ValueObjects;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;

public interface IEndpointDestinationValidator
{
    Task ValidateAsync(
        EndpointUrl url,
        CancellationToken cancellationToken = default);
}

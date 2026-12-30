namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.DTOs;

public sealed record CreateEndpointResultDto(
    EndpointDto Endpoint,
    string SigningSecret);

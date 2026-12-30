namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.DTOs;

public sealed record EndpointDeliveryDetails(
    string Url,
    string SigningSecret);

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;

public interface IEndpointSigningSecretGenerator
{
    string Generate();
}

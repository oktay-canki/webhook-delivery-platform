namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;

public interface IEndpointSecretProtector
{
    string Protect(string plaintext);

    string Unprotect(string protectedValue);
}

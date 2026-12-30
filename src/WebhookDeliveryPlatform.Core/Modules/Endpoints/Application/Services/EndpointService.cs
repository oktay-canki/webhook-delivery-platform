using WebhookDeliveryPlatform.Core.BuildingBlocks.Application;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Exceptions;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.DTOs;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.ValueObjects;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Services;

public sealed class EndpointService(
    IEndpointRepository endpointRepository,
    IEndpointDestinationValidator destinationValidator,
    IEndpointSigningSecretGenerator signingSecretGenerator,
    IEndpointSecretProtector secretProtector,
    IUnitOfWork unitOfWork) : IEndpointService, IEndpointDeliveryDetailsProvider
{
    public async Task<EndpointDto?> GetByIdAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await endpointRepository.GetByIdAsync(
            accountId,
            endpointId,
            cancellationToken);

        return endpoint is null ? null : MapToDto(endpoint);
    }

    public async Task<CreateEndpointResultDto> CreateAsync(
        Guid accountId,
        string url,
        CancellationToken cancellationToken = default)
    {
        var endpointUrl = new EndpointUrl(url);

        await destinationValidator.ValidateAsync(
            endpointUrl,
            cancellationToken);

        var signingSecret = signingSecretGenerator.Generate();
        var encryptedSigningSecret = secretProtector.Protect(signingSecret);

        var endpoint = new Endpoint(
            accountId,
            endpointUrl,
            encryptedSigningSecret);

        await endpointRepository.AddAsync(
            endpoint,
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateEndpointResultDto(
            MapToDto(endpoint),
            signingSecret);
    }

    public async Task<EndpointDto> UpdateUrlAsync(
        Guid accountId,
        Guid endpointId,
        string url,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await GetRequiredEndpointAsync(
            accountId,
            endpointId,
            cancellationToken);

        var endpointUrl = new EndpointUrl(url);

        await destinationValidator.ValidateAsync(
            endpointUrl,
            cancellationToken);

        endpoint.UpdateUrl(endpointUrl);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(endpoint);
    }

    public async Task ActivateAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await GetRequiredEndpointAsync(
            accountId,
            endpointId,
            cancellationToken);

        endpoint.Activate();

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await GetRequiredEndpointAsync(
            accountId,
            endpointId,
            cancellationToken);

        endpoint.Deactivate();

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default)
    {
        var endpoint = await GetRequiredEndpointAsync(
            accountId,
            endpointId,
            cancellationToken);

        endpoint.Delete();

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Endpoint> GetRequiredEndpointAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken)
    {
        var endpoint = await endpointRepository.GetByIdAsync(
            accountId,
            endpointId,
            cancellationToken);

        if (endpoint is null)
            throw new NotFoundException(
                $"Endpoint with ID '{endpointId}' was not found.");

        return endpoint;
    }

    public async Task<EndpointDeliveryDetails?> GetForDeliveryAsync(
    Guid accountId,
    Guid endpointId,
    CancellationToken cancellationToken = default)
    {
        var endpoint = await endpointRepository.GetByIdAsync(
            accountId,
            endpointId,
            cancellationToken);

        if (endpoint is null || !endpoint.IsActive)
            return null;

        var signingSecret = secretProtector.Unprotect(
            endpoint.EncryptedSigningSecret);

        return new EndpointDeliveryDetails(
            endpoint.Url.Value,
            signingSecret);
    }

    private static EndpointDto MapToDto(Endpoint endpoint)
    {
        return new EndpointDto(
            endpoint.Id,
            endpoint.AccountId,
            endpoint.Url.Value,
            endpoint.Status,
            endpoint.CreatedAt,
            endpoint.UpdatedAt);
    }
}

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Services;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Persistence;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Security;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure;

public static class EndpointsDependencyInjection
{
    public static IServiceCollection AddEndpointsModule(
    this IServiceCollection services,
    IConfiguration configuration)
    {
        services.AddSingleton<IEndpointDnsResolver, SystemEndpointDnsResolver>();

        services.AddSingleton<
            IEndpointDestinationValidator,
            EndpointDestinationValidator>();

        services.AddScoped<IEndpointRepository, EndpointRepository>();

        services.AddScoped<EndpointService>();

        services.AddScoped<IEndpointService>(
            provider => provider.GetRequiredService<EndpointService>());

        services.AddScoped<IEndpointDeliveryDetailsProvider>(
            provider => provider.GetRequiredService<EndpointService>());

        services.AddSingleton<
            IEndpointSigningSecretGenerator,
            EndpointSigningSecretGenerator>();

        services.AddSingleton<
            IEndpointSecretProtector,
            EndpointSecretProtector>();

        return services;
    }
}

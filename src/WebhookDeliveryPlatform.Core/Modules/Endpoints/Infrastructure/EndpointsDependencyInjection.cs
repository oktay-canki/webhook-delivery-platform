using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure;

public static class EndpointsDependencyInjection
{
    public static IServiceCollection AddEndpointsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register Endpoints dependencies.

        return services;
    }
}

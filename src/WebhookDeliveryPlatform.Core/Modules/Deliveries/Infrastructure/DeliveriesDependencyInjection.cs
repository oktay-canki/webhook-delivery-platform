using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace WebhookDeliveryPlatform.Core.Modules.Deliveries.Infrastructure;

public static class DeliveriesDependencyInjection
{
    public static IServiceCollection AddDeliveriesModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register Deliveries dependencies.

        return services;
    }
}

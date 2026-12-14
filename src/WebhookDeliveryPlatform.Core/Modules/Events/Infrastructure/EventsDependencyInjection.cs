using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace WebhookDeliveryPlatform.Core.Modules.Events.Infrastructure;

public static class EventsDependencyInjection
{
    public static IServiceCollection AddEventsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register Events dependencies.

        return services;
    }
}

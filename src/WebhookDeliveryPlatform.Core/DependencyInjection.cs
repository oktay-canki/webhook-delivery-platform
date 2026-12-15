using Microsoft.Extensions.DependencyInjection;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Configuration;
using WebhookDeliveryPlatform.Core.Infrastructure.Persistence;
using WebhookDeliveryPlatform.Core.Infrastructure.Redis;


namespace WebhookDeliveryPlatform.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddScoped<
            IApplicationEventDispatcher,
            ApplicationEventDispatcher>();

        services.AddPlatformOptions();
        services.AddPersistence();
        services.AddRedis();

        return services;
    }
}

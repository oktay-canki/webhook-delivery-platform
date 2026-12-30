using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Application.Events;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Configuration;
using WebhookDeliveryPlatform.Core.Infrastructure.Persistence;
using WebhookDeliveryPlatform.Core.Infrastructure.Redis;
using WebhookDeliveryPlatform.Core.Infrastructure.Security;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure;

namespace WebhookDeliveryPlatform.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddCore(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<
            IApplicationEventDispatcher,
            ApplicationEventDispatcher>();

        services.AddPlatformOptions();
        services.AddPersistence();
        services.AddRedis();

        services.AddPlatformDataProtection(configuration);

        services.AddEndpointsModule(configuration);

        return services;
    }
}

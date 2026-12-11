using Microsoft.Extensions.DependencyInjection;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Configuration;

namespace WebhookDeliveryPlatform.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddPlatformOptions();

        return services;
    }
}

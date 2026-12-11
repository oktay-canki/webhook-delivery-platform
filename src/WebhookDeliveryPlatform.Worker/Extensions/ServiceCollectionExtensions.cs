namespace WebhookDeliveryPlatform.Worker.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWorkerServices(this IServiceCollection services)
    {
        services.AddHostedService<Worker>();

        return services;
    }
}

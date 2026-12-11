using WebhookDeliveryPlatform.Api.Configuration.ExceptionHandling;

namespace WebhookDeliveryPlatform.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddOpenApi();

        services.AddHealthChecks();

        services.AddProblemDetailsConfiguration();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }
}

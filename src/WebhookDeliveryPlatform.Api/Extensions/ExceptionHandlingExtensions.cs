using WebhookDeliveryPlatform.Api.Configuration.ExceptionHandling;

namespace WebhookDeliveryPlatform.Api.Extensions;

public static class ExceptionHandlingExtensions
{
    public static IServiceCollection AddApiExceptionHandling(
        this IServiceCollection services)
    {
        services.AddProblemDetailsConfiguration();

        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }
}

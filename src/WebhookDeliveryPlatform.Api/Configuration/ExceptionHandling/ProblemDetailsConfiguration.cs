namespace WebhookDeliveryPlatform.Api.Configuration.ExceptionHandling;

public static class ProblemDetailsConfiguration
{
    public static IServiceCollection AddProblemDetailsConfiguration(
        this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Instance ??=
                    context.HttpContext.Request.Path;

                context.ProblemDetails.Extensions["traceId"] =
                    context.HttpContext.TraceIdentifier;
            };
        });

        return services;
    }
}

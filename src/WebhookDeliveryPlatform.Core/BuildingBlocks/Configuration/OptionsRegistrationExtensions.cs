using Microsoft.Extensions.DependencyInjection;

namespace WebhookDeliveryPlatform.Core.BuildingBlocks.Configuration;

public static class OptionsRegistrationExtensions
{
    public static IServiceCollection AddPlatformOptions(this IServiceCollection services)
    {
        services
            .AddOptions<WebhookDeliveryOptions>()
            .BindConfiguration(WebhookDeliveryOptions.SectionName)
            .Validate(
                options => options.TimeoutSeconds > 0,
                "Webhook timeout must be greater than zero.")
            .Validate(
                options => options.MaxAttempts >= 1,
                "Maximum attempts must be at least one.")
            .Validate(
                options => options.InitialRetryDelaySeconds > 0,
                "Initial retry delay must be greater than zero.")
            .Validate(
                options => options.MaxRetryDelaySeconds >= options.InitialRetryDelaySeconds,
                "Maximum retry delay must be greater than or equal to initial retry delay.")
            .ValidateOnStart();

        return services;
    }
}

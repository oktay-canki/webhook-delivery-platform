using Microsoft.Extensions.DependencyInjection;

namespace WebhookDeliveryPlatform.Core.BuildingBlocks.Configuration;

public static class OptionsRegistrationExtensions
{
    public static IServiceCollection AddPlatformOptions(this IServiceCollection services)
    {
        services
            .AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                "Database connection string is required.")
            .ValidateOnStart();

        services
            .AddOptions<RabbitMqOptions>()
            .BindConfiguration(RabbitMqOptions.SectionName)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.HostName),
                "RabbitMQ hostname is required.")
            .Validate(
                options => options.Port is >= 1 and <= 65535,
                "RabbitMQ port must be between 1 and 65535.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.UserName),
                "RabbitMQ username is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Password),
                "RabbitMQ password is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.VirtualHost),
                "RabbitMQ virtual host is required.")
            .ValidateOnStart();

        services
            .AddOptions<RedisOptions>()
            .BindConfiguration(RedisOptions.SectionName)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                "Redis connection string is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.InstanceName),
                "Redis instance name is required.")
            .ValidateOnStart();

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

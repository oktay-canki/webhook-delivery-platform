
using Microsoft.Extensions.DependencyInjection;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Configuration;

namespace WebhookDeliveryPlatform.Core.Infrastructure.Messaging;

public static class RabbitMqDependencyInjection
{
    public static IServiceCollection AddRabbitMq(
        this IServiceCollection services)
    {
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

        services.AddSingleton<RabbitMqConnection>();

        return services;
    }
}

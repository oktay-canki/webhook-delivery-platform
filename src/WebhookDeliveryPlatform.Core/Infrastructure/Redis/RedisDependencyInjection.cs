
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Configuration;

namespace WebhookDeliveryPlatform.Core.Infrastructure.Redis;

public static class RedisDependencyInjection
{
    public static IServiceCollection AddRedis(
        this IServiceCollection services)
    {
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

        services.AddSingleton<IConnectionMultiplexer>(serviceProvider =>
        {
            var redisOptions = serviceProvider
                .GetRequiredService<IOptions<RedisOptions>>()
                .Value;

            var configuration = ConfigurationOptions.Parse(
                redisOptions.ConnectionString);

            configuration.AbortOnConnectFail = redisOptions.AbortOnConnectFail;

            return ConnectionMultiplexer.Connect(configuration);
        });

        return services;
    }
}

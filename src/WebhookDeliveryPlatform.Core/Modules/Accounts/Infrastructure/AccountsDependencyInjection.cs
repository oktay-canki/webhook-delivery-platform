using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure;

public static class AccountsDependencyInjection
{
    public static IServiceCollection AddAccountsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register Accounts dependencies.

        return services;
    }
}

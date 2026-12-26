using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Application;
using WebhookDeliveryPlatform.Core.Infrastructure.Persistence;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Application.Services;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Persistence;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Security;
using WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

namespace WebhookDeliveryPlatform.IntegrationTests.Modules.Accounts.Infrastructure;

[Collection(IntegrationTestCollection.Name)]
public sealed class AccountsDependencyInjectionTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task AddAccountsModule_ShouldRegisterAllServices()
    {
        // Arrange
        var services = new ServiceCollection();

        var configuration = new ConfigurationBuilder().Build();

        services.AddDbContext<AppDbContext>(options =>
            options
                .UseNpgsql(fixture.ConnectionString)
                .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork>(
            serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());

        services.AddAccountsModule(configuration);

        await using var serviceProvider = services.BuildServiceProvider();

        // Act
        using var scope = serviceProvider.CreateScope();

        var accountService = scope.ServiceProvider.GetRequiredService<IAccountService>();
        var accountRepository = scope.ServiceProvider.GetRequiredService<IAccountRepository>();
        var apiKeyRepository = scope.ServiceProvider.GetRequiredService<IApiKeyRepository>();
        var apiKeyGenerator = scope.ServiceProvider.GetRequiredService<IApiKeyGenerator>();
        var apiKeyHasher = scope.ServiceProvider.GetRequiredService<IApiKeyHasher>();
        var apiKeyService = scope.ServiceProvider.GetRequiredService<IApiKeyService>();
        var apiKeyValidator = scope.ServiceProvider.GetRequiredService<IApiKeyValidator>();

        // Assert
        Assert.IsType<AccountService>(accountService);
        Assert.IsType<AccountRepository>(accountRepository);
        Assert.IsType<ApiKeyRepository>(apiKeyRepository);
        Assert.IsType<ApiKeyGenerator>(apiKeyGenerator);
        Assert.IsType<ApiKeyHasher>(apiKeyHasher);
        Assert.IsType<ApiKeyService>(apiKeyService);
        Assert.IsType<ApiKeyValidator>(apiKeyValidator);
    }
}

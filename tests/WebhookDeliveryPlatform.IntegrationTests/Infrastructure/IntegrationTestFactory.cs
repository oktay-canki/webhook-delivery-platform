
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

public sealed class IntegrationTestFactory(IntegrationTestFixture fixture)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Database:ConnectionString"] = fixture.ConnectionString,

                    ["Redis:ConnectionString"] = fixture.RedisConnectionString,
                    ["Redis:InstanceName"] = "WebhookDeliveryPlatform:IntegrationTests:",
                    ["Redis:AbortOnConnectFail"] = "false"
                });
        });
    }
}

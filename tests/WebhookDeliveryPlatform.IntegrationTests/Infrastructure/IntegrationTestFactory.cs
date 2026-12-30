using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

public sealed class IntegrationTestFactory(IntegrationTestFixture fixture)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("Database:ConnectionString", fixture.ConnectionString);

        builder.UseSetting("Redis:ConnectionString", fixture.RedisConnectionString);
        builder.UseSetting("Redis:InstanceName", "WebhookDeliveryPlatform:IntegrationTests:");
        builder.UseSetting("Redis:AbortOnConnectFail", "false");

        builder.UseSetting("DataProtection:CertificatePath", fixture.Certificate.PfxPath);
        builder.UseSetting("DataProtection:CertificatePasswordFilePath", fixture.Certificate.PasswordPath);
    }
}

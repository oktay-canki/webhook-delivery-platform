using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

namespace WebhookDeliveryPlatform.IntegrationTests.Api;

[Collection(IntegrationTestCollection.Name)]
public sealed class ApiStartupTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task Should_Start_Api_With_Test_Dependencies()
    {
        var certificateDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WebhookDeliveryPlatform",
            "secrets");

        Environment.SetEnvironmentVariable(
            "DataProtection__CertificatePath",
            Path.Combine(certificateDirectory, "data-protection.pfx"));

        Environment.SetEnvironmentVariable(
            "DataProtection__CertificatePasswordFilePath",
            Path.Combine(certificateDirectory, "data-protection-password.txt"));

        using var factory = new IntegrationTestFactory(fixture);
        using var client = factory.CreateClient();

        var redis = factory.Services
            .GetRequiredService<IConnectionMultiplexer>();

        await redis.GetDatabase().PingAsync();

        var response = await client.GetAsync("/health");

        response.EnsureSuccessStatusCode();
    }
}

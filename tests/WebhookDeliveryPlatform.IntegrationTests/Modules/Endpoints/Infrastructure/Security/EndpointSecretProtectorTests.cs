
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;
using WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

namespace WebhookDeliveryPlatform.IntegrationTests.Modules.Endpoints.Infrastructure.Security;

[Collection(IntegrationTestCollection.Name)]
public sealed class EndpointSecretProtectorTests(
    IntegrationTestFixture fixture)
{
    [Fact]
    public async Task Unprotect_AfterApplicationRestart_ReturnsOriginalSecret()
    {
        await fixture.ResetDatabaseAsync();

        const string signingSecret =
            "test-endpoint-signing-secret-123456";

        string protectedSecret;

        // First application instance: protect the secret.
        using (var firstFactory = new IntegrationTestFactory(fixture))
        using (var firstClient = firstFactory.CreateClient())
        {
            var protector = firstFactory.Services
                .GetRequiredService<IEndpointSecretProtector>();

            protectedSecret = protector.Protect(signingSecret);
        }

        Assert.NotEqual(signingSecret, protectedSecret);

        // Verify that the Data Protection key was persisted to PostgreSQL.
        fixture.DbContext.ChangeTracker.Clear();

        Assert.True(
            await fixture.DbContext.DataProtectionKeys.AnyAsync());

        // Second application instance: load the persisted key and decrypt.
        using (var secondFactory = new IntegrationTestFactory(fixture))
        using (var secondClient = secondFactory.CreateClient())
        {
            var protector = secondFactory.Services
                .GetRequiredService<IEndpointSecretProtector>();

            var unprotectedSecret = protector.Unprotect(protectedSecret);

            Assert.Equal(signingSecret, unprotectedSecret);
        }
    }
}

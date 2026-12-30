using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

namespace WebhookDeliveryPlatform.IntegrationTests.Api;

[Collection(IntegrationTestCollection.Name)]
public sealed class DataProtectionTests(IntegrationTestFixture fixture)
{
    private static IDataProtector Protector(IntegrationTestFactory factory) =>
        factory.Services.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("tests");

    [Fact]
    public async Task Keys_are_encrypted_persisted_and_removed_by_reset()
    {
        await fixture.ResetDatabaseAsync();

        string payload;
        using (var first = new IntegrationTestFactory(fixture))
        {
            payload = Protector(first).Protect("hello");
        }

        var keys = await fixture.DbContext.DataProtectionKeys.AsNoTracking().ToListAsync();
        Assert.NotEmpty(keys);
        Assert.All(keys, key => Assert.Contains("EncryptedData", key.Xml));

        // A restarted app can still read the value
        using (var second = new IntegrationTestFactory(fixture))
        {
            Assert.Equal("hello", Protector(second).Unprotect(payload));
        }

        await fixture.ResetDatabaseAsync();
        Assert.False(await fixture.DbContext.DataProtectionKeys.AnyAsync());

        // A new app can't read old data, but works with a new key
        using var third = new IntegrationTestFactory(fixture);
        var protector = Protector(third);

        Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect(payload));
        Assert.Equal("new", protector.Unprotect(protector.Protect("new")));
    }
}

using Microsoft.EntityFrameworkCore;

namespace WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

[Collection(IntegrationTestCollection.Name)]
public sealed class RespawnTests(IntegrationTestFixture fixture)
{
    [Fact]
    public async Task Should_Clear_Database_Without_Removing_Migration_History()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        // Act
        // Insert a real entity using your existing Account implementation.

        await fixture.ResetDatabaseAsync();

        // Assert
        var hasAccounts = await fixture.DbContext.Accounts.AnyAsync();

        var hasMigrationHistory = await fixture.DbContext.Database
            .SqlQueryRaw<int>(
                """SELECT COUNT(*)::int AS "Value" FROM "__EFMigrationsHistory" """)
            .SingleAsync();

        Assert.False(hasAccounts);
        Assert.True(hasMigrationHistory > 0);
    }
}

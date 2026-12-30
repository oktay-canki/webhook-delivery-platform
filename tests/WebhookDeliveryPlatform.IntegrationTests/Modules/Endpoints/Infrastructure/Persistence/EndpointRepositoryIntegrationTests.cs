
using Microsoft.EntityFrameworkCore;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.ValueObjects;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Persistence;
using WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

namespace WebhookDeliveryPlatform.IntegrationTests.Modules.Endpoints.Infrastructure.Persistence;

[Collection(IntegrationTestCollection.Name)]
public sealed class EndpointRepositoryIntegrationTests(IntegrationTestFixture fixture)
{
    private EndpointRepository CreateSut()
    {
        return new EndpointRepository(fixture.DbContext);
    }

    [Fact]
    public async Task AddAsync_ShouldPersistEndpoint()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var endpoint = CreateEndpoint(account.Id);
        var sut = CreateSut();

        // Act
        await sut.AddAsync(endpoint);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var persistedEndpoint = await fixture.DbContext.Endpoints
            .AsNoTracking()
            .SingleAsync(x => x.Id == endpoint.Id);

        // Assert
        Assert.Equal(endpoint.Id, persistedEndpoint.Id);
        Assert.Equal(account.Id, persistedEndpoint.AccountId);
        Assert.Equal(endpoint.Url.Value, persistedEndpoint.Url.Value);
        Assert.Equal(endpoint.Status, persistedEndpoint.Status);
        Assert.Equal(
            endpoint.EncryptedSigningSecret,
            persistedEndpoint.EncryptedSigningSecret);
        Assert.Null(persistedEndpoint.DeletedAt);
    }

    [Fact]
    public async Task GetByIdAsync_WhenEndpointExists_ReturnsEndpoint()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var endpoint = await CreateEndpointAsync(account.Id);
        var sut = CreateSut();

        // Act
        var result = await sut.GetByIdAsync(account.Id, endpoint.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(endpoint.Id, result.Id);
        Assert.Equal(account.Id, result.AccountId);
        Assert.Equal(endpoint.Url.Value, result.Url.Value);
    }

    [Fact]
    public async Task GetByIdAsync_WhenAccountDoesNotOwnEndpoint_ReturnsNull()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var firstAccount = await CreateAccountAsync("First Account");
        var secondAccount = await CreateAccountAsync("Second Account");
        var endpoint = await CreateEndpointAsync(firstAccount.Id);

        var sut = CreateSut();

        // Act
        var result = await sut.GetByIdAsync(secondAccount.Id, endpoint.Id);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdAsync_WhenEndpointIsDeleted_ReturnsNull()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var endpoint = await CreateEndpointAsync(account.Id);

        endpoint.Delete();
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var sut = CreateSut();

        // Act
        var result = await sut.GetByIdAsync(account.Id, endpoint.Id);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdAsync_WhenEndpointDoesNotExist_ReturnsNull()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var sut = CreateSut();

        // Act
        var result = await sut.GetByIdAsync(account.Id, Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }


    [Fact]
    public async Task UpdateUrl_ShouldPersistAndReconstructEndpointUrl()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var endpoint = await CreateEndpointAsync(account.Id);

        var updatedUrl = new EndpointUrl(
            "https://example.org/new-webhook");

        // Act
        endpoint.UpdateUrl(updatedUrl);

        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var persistedEndpoint = await fixture.DbContext.Endpoints
            .AsNoTracking()
            .SingleAsync(x => x.Id == endpoint.Id);

        // Assert
        Assert.IsType<EndpointUrl>(persistedEndpoint.Url);
        Assert.Equal(updatedUrl.Value, persistedEndpoint.Url.Value);
    }


    [Fact]
    public async Task Delete_ShouldPersistDeletedAtAndUpdatedAt()
    {
        // Arrange
        await fixture.ResetDatabaseAsync();

        var account = await CreateAccountAsync();
        var endpoint = await CreateEndpointAsync(account.Id);

        var originalUpdatedAt = endpoint.UpdatedAt;

        // Act
        endpoint.Delete();

        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        var persistedEndpoint = await fixture.DbContext.Endpoints
            .AsNoTracking()
            .SingleAsync(x => x.Id == endpoint.Id);

        // Assert
        Assert.NotNull(persistedEndpoint.DeletedAt);
        Assert.True(persistedEndpoint.UpdatedAt > originalUpdatedAt);
        Assert.Equal(
            persistedEndpoint.DeletedAt,
            persistedEndpoint.UpdatedAt);
    }



    private async Task<Account> CreateAccountAsync(
        string name = "Test Account")
    {
        var account = new Account(name);

        fixture.DbContext.Accounts.Add(account);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        return account;
    }

    private async Task<Endpoint> CreateEndpointAsync(Guid accountId)
    {
        var endpoint = CreateEndpoint(accountId);

        fixture.DbContext.Endpoints.Add(endpoint);
        await fixture.DbContext.SaveChangesAsync();

        fixture.DbContext.ChangeTracker.Clear();

        return await fixture.DbContext.Endpoints
            .SingleAsync(x => x.Id == endpoint.Id);
    }

    private static Endpoint CreateEndpoint(Guid accountId)
    {
        return new Endpoint(
            accountId,
            new EndpointUrl("https://example.com/webhooks"),
            "encrypted-signing-secret");
    }
}

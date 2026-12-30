
using Moq;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Application;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Exceptions;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Services;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.ValueObjects;

namespace WebhookDeliveryPlatform.UnitTests.Modules.Endpoints.Application.Services;

public class EndpointServiceTests
{
    private readonly Mock<IEndpointRepository> _endpointRepositoryMock = new();
    private readonly Mock<IEndpointDestinationValidator> _destinationValidatorMock = new();
    private readonly Mock<IEndpointSigningSecretGenerator> _signingSecretGeneratorMock = new();
    private readonly Mock<IEndpointSecretProtector> _secretProtectorMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    private readonly EndpointService _sut;

    public EndpointServiceTests()
    {
        _sut = new EndpointService(
            _endpointRepositoryMock.Object,
            _destinationValidatorMock.Object,
            _signingSecretGeneratorMock.Object,
            _secretProtectorMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task GetByIdAsync_WhenEndpointExists_ReturnsMappedDto()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var endpoint = CreateEndpoint(accountId);

        _endpointRepositoryMock
            .Setup(x => x.GetByIdAsync(
                accountId,
                endpoint.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        // Act
        var result = await _sut.GetByIdAsync(accountId, endpoint.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(endpoint.Id, result.Id);
        Assert.Equal(endpoint.AccountId, result.AccountId);
        Assert.Equal(endpoint.Url.Value, result.Url);
        Assert.Equal(endpoint.Status, result.Status);
        Assert.Equal(endpoint.CreatedAt, result.CreatedAt);
        Assert.Equal(endpoint.UpdatedAt, result.UpdatedAt);

        _endpointRepositoryMock.Verify(
            x => x.GetByIdAsync(
                accountId,
                endpoint.Id,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenEndpointDoesNotExist_ReturnsNull()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var endpointId = Guid.NewGuid();

        _endpointRepositoryMock
            .Setup(x => x.GetByIdAsync(
                accountId,
                endpointId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Endpoint?)null);

        // Act
        var result = await _sut.GetByIdAsync(accountId, endpointId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_WithValidInput_CreatesEndpointAndReturnsSigningSecret()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        const string url = "https://example.com/webhooks";
        const string signingSecret = "generated-signing-secret";
        const string encryptedSecret = "encrypted-signing-secret";

        Endpoint? addedEndpoint = null;

        _destinationValidatorMock
            .Setup(x => x.ValidateAsync(
                It.Is<EndpointUrl>(value => value.Value == url),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _signingSecretGeneratorMock
            .Setup(x => x.Generate())
            .Returns(signingSecret);

        _secretProtectorMock
            .Setup(x => x.Protect(signingSecret))
            .Returns(encryptedSecret);

        _endpointRepositoryMock
            .Setup(x => x.AddAsync(
                It.IsAny<Endpoint>(),
                It.IsAny<CancellationToken>()))
            .Callback<Endpoint, CancellationToken>((endpoint, _) =>
                addedEndpoint = endpoint)
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _sut.CreateAsync(accountId, url);

        // Assert
        Assert.NotNull(addedEndpoint);
        Assert.Equal(accountId, addedEndpoint.AccountId);
        Assert.Equal(url, addedEndpoint.Url.Value);
        Assert.Equal(encryptedSecret, addedEndpoint.EncryptedSigningSecret);

        Assert.Equal(signingSecret, result.SigningSecret);
        Assert.Equal(addedEndpoint.Id, result.Endpoint.Id);
        Assert.Equal(url, result.Endpoint.Url);

        _destinationValidatorMock.Verify(
            x => x.ValidateAsync(
                It.IsAny<EndpointUrl>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _secretProtectorMock.Verify(
            x => x.Protect(signingSecret),
            Times.Once);

        _endpointRepositoryMock.Verify(
            x => x.AddAsync(
                It.IsAny<Endpoint>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateUrlAsync_WhenEndpointExists_ValidatesAndUpdatesUrl()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var endpoint = CreateEndpoint(accountId);
        const string newUrl = "https://new-example.com/webhooks";

        _endpointRepositoryMock
            .Setup(x => x.GetByIdAsync(
                accountId,
                endpoint.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        _destinationValidatorMock
            .Setup(x => x.ValidateAsync(
                It.Is<EndpointUrl>(value => value.Value == newUrl),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _sut.UpdateUrlAsync(
            accountId,
            endpoint.Id,
            newUrl);

        // Assert
        Assert.Equal(newUrl, endpoint.Url.Value);
        Assert.Equal(newUrl, result.Url);

        _destinationValidatorMock.Verify(
            x => x.ValidateAsync(
                It.IsAny<EndpointUrl>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateUrlAsync_WhenDestinationIsInvalid_DoesNotUpdateEndpoint()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var endpoint = CreateEndpoint(accountId);
        var originalUrl = endpoint.Url.Value;
        const string newUrl = "https://private.example.com";

        _endpointRepositoryMock
            .Setup(x => x.GetByIdAsync(
                accountId,
                endpoint.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        _destinationValidatorMock
            .Setup(x => x.ValidateAsync(
                It.IsAny<EndpointUrl>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Invalid destination."));

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.UpdateUrlAsync(accountId, endpoint.Id, newUrl));

        // Assert
        Assert.Equal(originalUrl, endpoint.Url.Value);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeactivateAsync_WhenEndpointDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var endpointId = Guid.NewGuid();

        _endpointRepositoryMock
            .Setup(x => x.GetByIdAsync(
                accountId,
                endpointId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Endpoint?)null);

        // Act
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.DeactivateAsync(accountId, endpointId));

        // Assert
        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetForDeliveryAsync_WhenEndpointIsActive_ReturnsDecryptedDeliveryDetails()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var endpoint = CreateEndpoint(accountId);
        const string signingSecret = "decrypted-signing-secret";

        _endpointRepositoryMock
            .Setup(x => x.GetByIdAsync(
                accountId,
                endpoint.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        _secretProtectorMock
            .Setup(x => x.Unprotect(endpoint.EncryptedSigningSecret))
            .Returns(signingSecret);

        // Act
        var result = await _sut.GetForDeliveryAsync(accountId, endpoint.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(endpoint.Url.Value, result.Url);
        Assert.Equal(signingSecret, result.SigningSecret);

        _secretProtectorMock.Verify(
            x => x.Unprotect(endpoint.EncryptedSigningSecret),
            Times.Once);
    }

    [Fact]
    public async Task GetForDeliveryAsync_WhenEndpointIsInactive_ReturnsNullWithoutUnprotectingSecret()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var endpoint = CreateEndpoint(accountId);
        endpoint.Deactivate();

        _endpointRepositoryMock
            .Setup(x => x.GetByIdAsync(
                accountId,
                endpoint.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        // Act
        var result = await _sut.GetForDeliveryAsync(accountId, endpoint.Id);

        // Assert
        Assert.Null(result);

        _secretProtectorMock.Verify(
            x => x.Unprotect(It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task GetForDeliveryAsync_WhenEndpointDoesNotExist_ReturnsNull()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        var endpointId = Guid.NewGuid();

        _endpointRepositoryMock
            .Setup(x => x.GetByIdAsync(
                accountId,
                endpointId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Endpoint?)null);

        // Act
        var result = await _sut.GetForDeliveryAsync(accountId, endpointId);

        // Assert
        Assert.Null(result);

        _secretProtectorMock.Verify(
            x => x.Unprotect(It.IsAny<string>()),
            Times.Never);
    }

    private static Endpoint CreateEndpoint(Guid accountId)
    {
        return new Endpoint(
            accountId,
            new EndpointUrl("https://example.com/webhooks"),
            "encrypted-signing-secret");
    }
}

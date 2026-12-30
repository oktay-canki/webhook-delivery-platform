
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.Enums;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.ValueObjects;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.Entities;

public class Endpoint
{
    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public EndpointUrl Url { get; private set; } = null!;
    public EndpointStatus Status { get; private set; }
    public string EncryptedSigningSecret { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    public bool IsActive => Status == EndpointStatus.Active && DeletedAt is null;
    public bool IsDeleted => DeletedAt is not null;

    private Endpoint() { }

    public Endpoint(Guid accountId, EndpointUrl url, string encryptedSigningSecret)
    {
        if (accountId == Guid.Empty)
            throw new ArgumentException("Account ID cannot be empty.", nameof(accountId));

        ArgumentNullException.ThrowIfNull(url);

        if (string.IsNullOrWhiteSpace(encryptedSigningSecret))
            throw new ArgumentException("Encrypted signing secret cannot be empty.", nameof(encryptedSigningSecret));

        Id = Guid.NewGuid();
        AccountId = accountId;
        Url = url;
        Status = EndpointStatus.Active;
        EncryptedSigningSecret = encryptedSigningSecret;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void UpdateUrl(EndpointUrl url)
    {
        EnsureNotDeleted();
        ArgumentNullException.ThrowIfNull(url);

        Url = url;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Activate()
    {
        EnsureNotDeleted();

        if (Status == EndpointStatus.Active)
            throw new InvalidOperationException("Endpoint is already active.");

        Status = EndpointStatus.Active;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Deactivate()
    {
        EnsureNotDeleted();

        if (Status == EndpointStatus.Inactive)
            throw new InvalidOperationException("Endpoint is already inactive.");

        Status = EndpointStatus.Inactive;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Delete()
    {
        EnsureNotDeleted();

        var now = DateTimeOffset.UtcNow;

        DeletedAt = now;
        UpdatedAt = now;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
            throw new InvalidOperationException("Deleted endpoints cannot be modified.");
    }
}

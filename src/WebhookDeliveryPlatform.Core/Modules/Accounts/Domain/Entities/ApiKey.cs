namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

public class ApiKey
{
    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public string KeyHash { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsActive => RevokedAt is null;

    private ApiKey() { }

    public ApiKey(Guid accountId, string keyHash)
    {
        if (accountId == Guid.Empty)
            throw new ArgumentException("Account ID cannot be empty.", nameof(accountId));

        if (string.IsNullOrWhiteSpace(keyHash))
            throw new ArgumentException("Key hash cannot be empty.", nameof(keyHash));

        Id = Guid.NewGuid();
        AccountId = accountId;
        KeyHash = keyHash;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Revoke()
    {
        if (RevokedAt is not null)
            return;

        RevokedAt = DateTimeOffset.UtcNow;
    }
}

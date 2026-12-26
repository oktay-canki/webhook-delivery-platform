using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Enums;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

public class Account
{
    public Guid Id { get; private set; }

    public string Name { get; private set; } = null!;

    public AccountStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private Account() { }

    public Account(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Account name cannot be empty.", nameof(name));

        Id = Guid.NewGuid();
        Name = name.Trim();
        Status = AccountStatus.Active;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Activate()
    {
        Status = AccountStatus.Active;
    }

    public void Deactivate()
    {
        Status = AccountStatus.Inactive;
    }
}

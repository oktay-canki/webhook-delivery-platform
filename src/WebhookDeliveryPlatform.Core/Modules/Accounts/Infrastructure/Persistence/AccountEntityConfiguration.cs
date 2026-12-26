using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Persistence;

public sealed class AccountEntityConfiguration
    : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");

        builder.HasKey(account => account.Id);

        builder.Property(account => account.Id)
            .ValueGeneratedNever();

        builder.Property(account => account.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(account => account.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(account => account.CreatedAt)
            .IsRequired();
    }
}

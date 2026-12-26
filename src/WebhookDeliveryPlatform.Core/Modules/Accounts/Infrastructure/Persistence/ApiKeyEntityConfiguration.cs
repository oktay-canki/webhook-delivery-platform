using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

namespace WebhookDeliveryPlatform.Core.Modules.Accounts.Infrastructure.Persistence;

public class ApiKeyEntityConfiguration : IEntityTypeConfiguration<ApiKey>
{
    public void Configure(EntityTypeBuilder<ApiKey> builder)
    {
        builder.ToTable("api_keys");

        builder.HasKey(apiKey => apiKey.Id);

        builder.Property(apiKey => apiKey.Id)
            .ValueGeneratedNever();

        builder.Property(apiKey => apiKey.AccountId)
            .IsRequired();

        builder.Property(apiKey => apiKey.KeyHash)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(apiKey => apiKey.CreatedAt)
            .IsRequired();

        builder.Property(apiKey => apiKey.RevokedAt);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(apiKey => apiKey.AccountId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(apiKey => apiKey.KeyHash)
            .IsUnique();

        builder.HasIndex(apiKey => apiKey.AccountId);
    }
}

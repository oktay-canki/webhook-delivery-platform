
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.Entities;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.ValueObjects;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Persistence;

public sealed class EndpointEntityConfiguration
    : IEntityTypeConfiguration<Endpoint>
{
    public void Configure(EntityTypeBuilder<Endpoint> builder)
    {
        builder.ToTable("endpoints");

        builder.HasKey(endpoint => endpoint.Id);

        builder.Property(endpoint => endpoint.Id)
            .ValueGeneratedNever();

        builder.Property(endpoint => endpoint.AccountId)
            .IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(endpoint => endpoint.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(endpoint => endpoint.Url)
            .IsRequired()
            .HasConversion(
                url => url.Value,
                value => new EndpointUrl(value))
            .HasMaxLength(2048);

        builder.Property(endpoint => endpoint.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(endpoint => endpoint.EncryptedSigningSecret)
            .IsRequired()
            .HasMaxLength(2048);

        builder.Property(endpoint => endpoint.CreatedAt)
            .IsRequired();

        builder.Property(endpoint => endpoint.UpdatedAt)
            .IsRequired();

        builder.Property(endpoint => endpoint.DeletedAt);

        builder.HasIndex(endpoint => endpoint.AccountId)
            .HasFilter("\"deleted_at\" IS NULL")
            .HasDatabaseName("IX_endpoints_AccountId_Active");
    }
}

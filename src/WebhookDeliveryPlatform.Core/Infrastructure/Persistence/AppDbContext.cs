using Microsoft.EntityFrameworkCore;
using WebhookDeliveryPlatform.Core.BuildingBlocks.Application;
using WebhookDeliveryPlatform.Core.Modules.Accounts.Domain.Entities;

namespace WebhookDeliveryPlatform.Core.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);
    }
}

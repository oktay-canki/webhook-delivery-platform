using Microsoft.EntityFrameworkCore;

namespace WebhookDeliveryPlatform.Core.Infrastructure.Persistence;

public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options) : DbContext(options);

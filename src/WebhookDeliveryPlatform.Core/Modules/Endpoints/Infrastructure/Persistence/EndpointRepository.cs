
using Microsoft.EntityFrameworkCore;
using WebhookDeliveryPlatform.Core.Infrastructure.Persistence;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Application.Contracts;
using WebhookDeliveryPlatform.Core.Modules.Endpoints.Domain.Entities;

namespace WebhookDeliveryPlatform.Core.Modules.Endpoints.Infrastructure.Persistence;

public sealed class EndpointRepository(AppDbContext dbContext)
    : IEndpointRepository
{
    public async Task<Endpoint?> GetByIdAsync(
        Guid accountId,
        Guid endpointId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Endpoints
            .FirstOrDefaultAsync(
                endpoint =>
                    endpoint.AccountId == accountId &&
                    endpoint.Id == endpointId &&
                    endpoint.DeletedAt == null,
                cancellationToken);
    }

    public async Task AddAsync(
        Endpoint endpoint,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Endpoints.AddAsync(
            endpoint,
            cancellationToken);
    }
}

using LE.Domain.Features.Review.Offline.Contracts.Repositories;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Review.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Review.Offline.Repositories;

public sealed class OfflineDeviceRepository(ReviewDBContext dbContext) : Repository<OfflineDevice>(dbContext), IOfflineDeviceRepository
{
    public Task<OfflineDevice?> LoadByTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        return dbContext.OfflineDevices.FirstOrDefaultAsync(device => device.TokenHash == tokenHash, cancellationToken);
    }

    public Task<OfflineDevice?> LoadByWipeKeyHashAsync(string wipeKeyHash, CancellationToken cancellationToken)
    {
        return dbContext.OfflineDevices.FirstOrDefaultAsync(device => device.WipeKeyHash == wipeKeyHash, cancellationToken);
    }
}

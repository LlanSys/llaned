using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Review.Offline.Contracts.Repositories;

public interface IOfflineDeviceRepository : IRepository<OfflineDevice>
{
    /// <summary>Loads the tracked device whose token has this SHA-256 hash.</summary>
    Task<OfflineDevice?> LoadByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Loads the tracked device whose wipe report key has this SHA-256 hash.</summary>
    Task<OfflineDevice?> LoadByWipeKeyHashAsync(string wipeKeyHash, CancellationToken cancellationToken);
}

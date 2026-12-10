using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Review.Offline.Contracts.Repositories;

public interface IOfflineSyncReceiptRepository : IRepository<OfflineSyncReceipt>
{
    /// <summary>Forgets a receipt staged for a change that was not applied, so a later save does not store it.</summary>
    void Discard(OfflineSyncReceipt receipt);
}

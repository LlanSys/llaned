using LE.Domain.Features.Review.Offline.Contracts.Repositories;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Review.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Review.Offline.Repositories;

public sealed class OfflineSyncReceiptRepository(ReviewDBContext dbContext) : Repository<OfflineSyncReceipt>(dbContext), IOfflineSyncReceiptRepository
{
    public void Discard(OfflineSyncReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        dbContext.Entry(receipt).State = EntityState.Detached;
    }
}

using LE.Domain.Features.Review.Offline.Contracts.Repositories;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Review.DataContext;

namespace LE.Persistence.Features.Review.Offline.Repositories;

public sealed class OfflineAuditRepository(ReviewDBContext dbContext) : Repository<OfflineAuditEntry>(dbContext), IOfflineAuditRepository
{
}

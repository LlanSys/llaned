using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Review.Offline.Contracts.Repositories;

public interface IOfflineAuditRepository : IRepository<OfflineAuditEntry>
{
}

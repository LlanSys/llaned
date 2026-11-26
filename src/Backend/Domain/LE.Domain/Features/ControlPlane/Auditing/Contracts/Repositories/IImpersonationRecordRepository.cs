using LE.Domain.Features.ControlPlane.Auditing.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.ControlPlane.Auditing.Contracts.Repositories;

public interface IImpersonationRecordRepository : IRepository<ImpersonationRecord>
{
}

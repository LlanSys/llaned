using LE.Domain.Features.ControlPlane.Auditing.Contracts.Repositories;
using LE.Domain.Features.ControlPlane.Auditing.Entities;
using LE.Persistence.Common;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.ControlPlane.DataContext;

namespace LE.Persistence.Features.ControlPlane.Auditing.Repositories;

internal sealed class ImpersonationRecordRepository : Repository<ImpersonationRecord>, IImpersonationRecordRepository
{
    public ImpersonationRecordRepository(ControlPlaneDBContext context) : base(context)
    {
    }
}

using LE.Domain.Features.ControlPlane.Tenants.Contracts.Repositories;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.Persistence.Common;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.ControlPlane.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.ControlPlane.Tenants.Repositories;

public class DeploymentStampRepository : Repository<DeploymentStamp>, IDeploymentStampRepository
{
    public DeploymentStampRepository(ControlPlaneDBContext context) : base(context)
    {
    }
}

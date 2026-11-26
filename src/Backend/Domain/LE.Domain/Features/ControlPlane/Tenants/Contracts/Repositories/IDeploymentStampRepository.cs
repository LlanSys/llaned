using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.ControlPlane.Tenants.Contracts.Repositories;

public interface IDeploymentStampRepository : IRepository<DeploymentStamp>
{
}

using System.Collections.Generic;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Stamps.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Stamps.Commands;

public record CreateDeploymentStampCommand(CreateDeploymentStampRequest Request) : IRequest<AppResponse<DeploymentStampResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("stamps")];
}

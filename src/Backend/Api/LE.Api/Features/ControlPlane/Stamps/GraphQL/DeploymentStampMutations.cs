using HotChocolate;
using HotChocolate.Types;
using MediatR;
using LE.Api.Common.Authorization;
using LE.Application.Features.ControlPlane.Stamps.Commands;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Stamps.Dtos;

namespace LE.Api.Features.ControlPlane.Stamps.GraphQL;

[ExtendObjectType(OperationTypeNames.Mutation)]
internal sealed class DeploymentStampMutations
{
    [GraphQLName("createDeploymentStamp")]
    [RequireGraphQLPermission(PlatformPermissions.ManageStamps)]
    public async Task<DeploymentStampPayload> CreateDeploymentStampAsync(
        CreateDeploymentStampRequest input, [Service] ISender sender, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new CreateDeploymentStampCommand(input), cancellationToken).ConfigureAwait(false);
        return DeploymentStampPayload.From(response);
    }

    [GraphQLName("updateDeploymentStamp")]
    [RequireGraphQLPermission(PlatformPermissions.ManageStamps)]
    public async Task<DeploymentStampPayload> UpdateDeploymentStampAsync(
        Guid id, UpdateDeploymentStampRequest input, [Service] ISender sender, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new UpdateDeploymentStampCommand(id, input), cancellationToken).ConfigureAwait(false);
        return DeploymentStampPayload.From(response);
    }
}

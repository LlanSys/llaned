using HotChocolate;
using HotChocolate.Types;
using MediatR;
using LE.Api.Common.Authorization;
using LE.Api.Common.GraphQL;
using LE.Application.Features.ControlPlane.Stamps.Queries;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Stamps.Dtos;

namespace LE.Api.Features.ControlPlane.Stamps.GraphQL;

[ExtendObjectType(OperationTypeNames.Query)]
internal sealed class DeploymentStampQueries
{
    [GraphQLName("deploymentStamps")]
    [RequireGraphQLPermission(PlatformPermissions.ViewStamps)]
    public async Task<IReadOnlyList<DeploymentStampResponse>> GetDeploymentStampsAsync(
        [Service] ISender sender, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetAllDeploymentStampsQuery(), cancellationToken).ConfigureAwait(false);
        return response.ToQueryResult() ?? [];
    }

    [GraphQLName("deploymentStamp")]
    [RequireGraphQLPermission(PlatformPermissions.ViewStamps)]
    public async Task<DeploymentStampResponse?> GetDeploymentStampAsync(
        Guid id, [Service] ISender sender, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetDeploymentStampByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return response.ToQueryResult();
    }
}

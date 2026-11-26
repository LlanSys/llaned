using HotChocolate;
using LE.Api.Common.GraphQL;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Stamps.Dtos;

namespace LE.Api.Features.ControlPlane.Stamps.GraphQL;

public sealed record DeploymentStampPayload(DeploymentStampResponse? Stamp, IReadOnlyList<GraphQLUserError> Errors)
{
    [GraphQLIgnore]
    internal static DeploymentStampPayload From(AppResponse<DeploymentStampResponse> response)
    {
        var (stamp, errors) = response.ToMutationResult();
        return new(stamp, errors);
    }
}

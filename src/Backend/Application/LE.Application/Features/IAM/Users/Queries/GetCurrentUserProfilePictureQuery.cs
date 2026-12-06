using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.IAM.Users.Contracts.Interfaces;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.Users.Queries;

public sealed record GetCurrentUserProfilePictureQuery(string UserId)
    : IRequest<AppResponse<ProfilePictureFile>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The profile picture is a user-uploaded file that must reflect a change or removal immediately.";
}

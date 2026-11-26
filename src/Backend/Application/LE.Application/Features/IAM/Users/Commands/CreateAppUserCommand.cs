using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.SharedKernel.Dtos.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Application.Features.IAM.Users.Commands;


public sealed record CreateAppUserCommand(CreateAppUserRequest Request, string UserId)
    : IRequest<AppResponse<AppUserResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> DirectInvalidationKeys => [];

    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("iam-admin")];
}

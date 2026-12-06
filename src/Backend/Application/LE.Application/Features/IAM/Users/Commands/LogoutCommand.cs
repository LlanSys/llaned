using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Application.Features.IAM.Users.Commands;

public sealed record LogoutCommand : IRequest<AppResponse<bool>>, INoCacheInvalidation;

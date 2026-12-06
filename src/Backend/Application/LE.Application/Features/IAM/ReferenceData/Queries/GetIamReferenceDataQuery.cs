using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.ReferenceData.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.IAM.ReferenceData.Queries;


public sealed record GetIamReferenceDataQuery : IRequest<AppResponse<IamReferenceDataResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "IAM reference data feeds administration forms and must show the current values.";
}

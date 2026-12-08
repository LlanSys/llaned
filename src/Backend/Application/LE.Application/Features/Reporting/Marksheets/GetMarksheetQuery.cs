using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Reporting.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using MediatR;

namespace LE.Application.Features.Reporting.Marksheets;

public sealed record GetMarksheetQuery(ReportingActor Actor, Guid OfferingId) : IRequest<AppResponse<MarksheetResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A draft marksheet always shows the marks as they are now.";
}

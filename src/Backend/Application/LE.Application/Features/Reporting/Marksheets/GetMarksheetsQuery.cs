using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Reporting.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using MediatR;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>The offerings the user may see marksheets for.</summary>
public sealed record GetMarksheetsQuery(ReportingActor Actor) : IRequest<AppResponse<IReadOnlyList<MarksheetSummaryResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offering roles live in AcademicRegistry, so reads stay live.";
}

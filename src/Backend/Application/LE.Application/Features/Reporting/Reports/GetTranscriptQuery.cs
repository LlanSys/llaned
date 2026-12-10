using LE.Application.Features.Reporting.Common;
using LE.Application.Features.Reporting.Marksheets;
using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Reporting.Reports;

/// <summary>A student's issued results as a PDF.</summary>
public sealed record GetTranscriptQuery(ReportingActor Actor, Guid StudentId, bool GradesOnly)
    : IRequest<AppResponse<MarksheetFile>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The file carries personal marks and always holds the latest issued results.";
}

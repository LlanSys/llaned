using LE.Application.Features.Reporting.Common;
using LE.Application.Features.Reporting.Marksheets;
using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Reporting.Reports;

/// <summary>A programme's issued results in a term, as a PDF or Excel file.</summary>
public sealed record GetConsolidatedMarksheetQuery(ReportingActor Actor, Guid ProgrammeId, Guid TermId, MarksheetFileFormat Format)
    : IRequest<AppResponse<MarksheetFile>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The file carries personal marks and always holds the latest issued results.";
}

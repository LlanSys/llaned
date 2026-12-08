using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Reporting.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>A marksheet as a file: an issued version, or the current draft. The file for the university system needs an issued one.</summary>
public sealed record GetMarksheetFileQuery(ReportingActor Actor, Guid OfferingId, MarksheetFileFormat Format, int? Version)
    : IRequest<AppResponse<MarksheetFile>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Files carry personal marks and a draft always shows the marks as they are now.";
}

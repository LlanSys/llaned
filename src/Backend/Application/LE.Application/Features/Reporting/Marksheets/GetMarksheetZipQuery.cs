using LE.Application.Features.Reporting.Common;
using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>The latest issued marksheets of several offerings, in one ZIP.</summary>
public sealed record GetMarksheetZipQuery(ReportingActor Actor, IReadOnlyList<Guid> OfferingIds, MarksheetFileFormat Format)
    : IRequest<AppResponse<MarksheetFile>>, IUncachedQuery
{
    public const int MaxOfferings = 50;

    string IUncachedQuery.CacheBypassReason => "Files carry personal marks and always hold the latest issued version.";
}

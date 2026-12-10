using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>Named AcademicRegistry operation for Reporting: the first students whose name or registration number matches.</summary>
public sealed record FindStudentsForReportingQuery(string Search, int Take) : IRequest<AppResponse<IReadOnlyList<StudentForReporting>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Searches are one-off and must find students added moments ago.";
}

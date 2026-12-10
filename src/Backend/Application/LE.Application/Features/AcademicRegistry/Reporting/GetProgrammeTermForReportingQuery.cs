using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>Named AcademicRegistry operation for Reporting: a programme's students and the courses they take in a term.</summary>
public sealed record GetProgrammeTermForReportingQuery(Guid ProgrammeId, Guid TermId) : IRequest<AppResponse<ProgrammeTermForReporting>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A consolidated marksheet must list students enrolled or withdrawn moments ago.";
}

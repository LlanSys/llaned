using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>Named AcademicRegistry operation for Reporting: a student and every course they have been enrolled in.</summary>
public sealed record GetStudentRecordForReportingQuery(Guid StudentId) : IRequest<AppResponse<StudentRecordForReporting>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A transcript must include courses added moments ago.";
}

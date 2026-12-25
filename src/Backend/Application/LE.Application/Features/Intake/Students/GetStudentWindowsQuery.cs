using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Students;

/// <summary>One page of the open, upcoming and recently closed submission windows on the offerings the student is actively enrolled on.</summary>
public sealed record GetStudentWindowsQuery(StudentActor Actor, int Page = 1, int PageSize = ListPaging.DefaultPageSize)
    : IRequest<AppResponse<AcademicPage<StudentWindowResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Submission window state controls whether a student may upload, so it must be read live.";
}

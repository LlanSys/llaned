using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Submissions.Marks.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Marks;

/// <summary>A student's own released marks. The student id must come from the student account, never from a request.</summary>
public sealed record GetStudentMarksQuery(Guid StudentId) : IRequest<AppResponse<IReadOnlyList<StudentMarkResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Reopened marks must disappear from students at once.";
}

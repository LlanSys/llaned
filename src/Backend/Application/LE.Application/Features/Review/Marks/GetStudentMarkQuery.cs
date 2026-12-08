using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Submissions.Marks.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Marks;

/// <summary>One of a student's own released marks with each question. Anyone else's, and unreleased marks, are not found.</summary>
public sealed record GetStudentMarkQuery(Guid StudentId, Guid Id) : IRequest<AppResponse<StudentMarkDetailResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Reopened marks must disappear from students at once.";
}

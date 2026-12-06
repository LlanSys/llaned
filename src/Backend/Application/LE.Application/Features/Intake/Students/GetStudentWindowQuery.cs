using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Students;

/// <summary>One of the student's windows with the receipt that counts and their upload history. Other windows are not found.</summary>
public sealed record GetStudentWindowQuery(StudentActor Actor, Guid BatchId) : IRequest<AppResponse<StudentWindowDetailResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Submission window state controls whether a student may upload, so it must be read live.";
}

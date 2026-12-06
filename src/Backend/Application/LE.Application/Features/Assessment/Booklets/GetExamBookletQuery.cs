using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Assessment.Booklets;

/// <summary>Booklets for the offering roster, or for one student when StudentId is set.</summary>
public sealed record GetExamBookletQuery(AssessmentActor Actor, Guid ExamId, Guid? StudentId)
    : IRequest<AppResponse<BookletFile>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The booklet file must be the current published version, and delivery is access-controlled.";
}

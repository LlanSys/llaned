using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Exams;

public sealed record GetExamQuery(AssessmentActor Actor, Guid ExamId) : IRequest<AppResponse<ExamDetailResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Exam detail is access-controlled and changes through the exam lifecycle, so it must be read fresh.";
}

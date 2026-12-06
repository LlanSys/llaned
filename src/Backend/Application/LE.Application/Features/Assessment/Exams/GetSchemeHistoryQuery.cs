using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Exams;

public sealed record GetSchemeHistoryQuery(AssessmentActor Actor, Guid ExamId) : IRequest<AppResponse<IReadOnlyList<SchemeResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Marking scheme history is access-controlled and must show a newly published version immediately.";
}

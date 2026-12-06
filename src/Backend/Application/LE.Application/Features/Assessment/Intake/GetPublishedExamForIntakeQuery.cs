using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Intake;

/// <summary>
/// Named Assessment operation for Intake: one exam with its status, active scheme version and printed anchors.
/// Callers apply their own row-level rules. Always live, never cached.
/// </summary>
public sealed record GetPublishedExamForIntakeQuery(Guid ExamId) : IRequest<AppResponse<PublishedExamResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Intake must see the current publication state of the exam, including withdrawals.";
}

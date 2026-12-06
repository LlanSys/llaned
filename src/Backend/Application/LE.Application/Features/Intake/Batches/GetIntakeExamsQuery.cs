using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Batches;

/// <summary>Published exams the actor can open a batch for.</summary>
public sealed record GetIntakeExamsQuery(IntakeActor Actor) : IRequest<AppResponse<IReadOnlyList<IntakeExamOptionResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Intake exam options depend on the caller's offering roles and publication state, which change elsewhere.";
}

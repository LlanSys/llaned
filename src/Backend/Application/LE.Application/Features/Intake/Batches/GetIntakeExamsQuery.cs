using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Batches;

/// <summary>One page of the published exams the actor can open a batch for, newest first, matching the search text if any.</summary>
public sealed record GetIntakeExamsQuery(IntakeActor Actor, string? Search, int Page, int PageSize)
    : IRequest<AppResponse<AcademicPage<IntakeExamOptionResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Intake exam options depend on the caller's offering roles and publication state, which change elsewhere.";
}

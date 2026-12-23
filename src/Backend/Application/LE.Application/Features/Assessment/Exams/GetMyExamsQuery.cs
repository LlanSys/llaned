using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Exams;

/// <summary>Exams the user can see: on offerings where they lecture or head the department, or all with manage-all.</summary>
public sealed record GetMyExamsQuery(AssessmentActor Actor, string? Status, Guid? OfferingId, int Page = 1, int PageSize = ListPaging.DefaultPageSize)
    : IRequest<AppResponse<AcademicPage<ExamSummaryResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The exam list is filtered by the caller's offering roles, which change in AcademicRegistry outside the exam commands.";
}

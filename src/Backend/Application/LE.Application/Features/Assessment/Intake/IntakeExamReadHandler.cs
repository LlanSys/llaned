using LE.Domain.Features.Assessment.Contracts;
using LE.Domain.Features.Assessment.Exams.Entities;
using LE.Domain.Features.Assessment.Exams.Enums;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Intake;

/// <summary>Serves Intake's named reads. Anchors follow the booklet renderer's order: sections, questions, then parts.</summary>
internal sealed class IntakeExamReadHandler(IAssessmentUnitOfWork unit)
    : IRequestHandler<GetPublishedExamForIntakeQuery, AppResponse<PublishedExamResponse>>,
        IRequestHandler<GetPublishedExamsForIntakeQuery, AppResponse<IReadOnlyList<PublishedExamResponse>>>
{
    public async Task<AppResponse<PublishedExamResponse>> Handle(GetPublishedExamForIntakeQuery request, CancellationToken cancellationToken)
    {
        var exam = await unit.Exams.LoadAsync(request.ExamId, cancellationToken).ConfigureAwait(false);

        if (exam is null)
        {
            return AppResponses.NotFound<PublishedExamResponse>("Exam not found.");
        }

        var anchors = ExamAnchorBuilder.Build(exam);
        return AppResponses.Success(Map(exam, anchors));
    }

    public async Task<AppResponse<IReadOnlyList<PublishedExamResponse>>> Handle(
        GetPublishedExamsForIntakeQuery request,
        CancellationToken cancellationToken)
    {
        var offeringIds = request.OfferingIds?.Distinct().ToList();
        var examIds = request.ExamIds?.Distinct().ToList();
        var exams = await unit.Exams.ListAsync(query =>
        {
            var filtered = examIds is null
                ? query.Where(item => item.Status == ExamStatus.Published)
                : query.Where(item => examIds.Contains(item.Id));

            if (offeringIds is not null)
            {
                filtered = filtered.Where(item => offeringIds.Contains(item.CourseOfferingId));
            }

            return filtered.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id);
        }, cancellationToken).ConfigureAwait(false);

        IReadOnlyList<PublishedExamResponse> result = exams.Select(exam => Map(exam, [])).ToList();
        return AppResponses.Success(result);
    }

    private static PublishedExamResponse Map(Exam exam, IReadOnlyList<ExamAnchorResponse> anchors)
    {
        return new PublishedExamResponse(exam.Id, exam.CourseOfferingId, exam.TermId, exam.Title, exam.Kind.ToString(),
            exam.Status.ToString(), exam.CurrentSchemeVersion, exam.ScheduledOn, anchors);
    }
}

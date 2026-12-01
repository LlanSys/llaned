using LE.Application.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Grading;

/// <summary>Serves Grading's named read of a scheme version. Targets carry their marks from the exam's questions.</summary>
internal sealed class GradingSchemeReadHandler(IAssessmentUnitOfWork unit) : IRequestHandler<GetMarkingSchemeForGradingQuery, AppResponse<MarkingSchemeForGrading>>
{
    public async Task<AppResponse<MarkingSchemeForGrading>> Handle(GetMarkingSchemeForGradingQuery request, CancellationToken cancellationToken)
    {
        var exam = await unit.Exams.LoadAsync(request.ExamId, cancellationToken).ConfigureAwait(false);

        if (exam is null)
        {
            return AppResponses.NotFound<MarkingSchemeForGrading>("Exam not found.");
        }

        var scheme = exam.Schemes.FirstOrDefault(item => item.Version == request.SchemeVersion);

        if (scheme is null)
        {
            return AppResponses.NotFound<MarkingSchemeForGrading>("Marking scheme version not found.");
        }

        var targets = exam.GradableTargets().Select(target => new GradableTargetResponse(target.QuestionId, target.PartId, target.Label,
            target.Type.ToString(), target.MaxMarks, target.OptionLabels)).ToList();

        return AppResponses.Success(new MarkingSchemeForGrading(exam.Id, exam.CourseOfferingId, exam.Title, scheme.Version, exam.TotalMarks, targets,
            ExamAnchorBuilder.Build(exam), scheme.ToResponse()));
    }
}

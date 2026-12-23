using LE.Application.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Contracts;
using LE.Domain.Features.Assessment.Exams.Entities;
using LE.Domain.Features.Assessment.Exams.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Exams;

/// <summary>
/// Exam authoring, moderation workflow and reads. Every request checks the actor's standing on the exam's
/// offering through the named AcademicRegistry operation before touching the aggregate.
/// </summary>
internal sealed class ExamHandler(IAssessmentUnitOfWork unit, ISender sender, TimeProvider clock)
    : IRequestHandler<CreateExamCommand, AppResponse<ExamDetailResponse>>,
        IRequestHandler<ChangeExamCommand, AppResponse<ExamDetailResponse>>,
        IRequestHandler<ExamWorkflowCommand, AppResponse<ExamDetailResponse>>,
        IRequestHandler<ReviseSchemeCommand, AppResponse<ExamDetailResponse>>,
        IRequestHandler<GetMyExamsQuery, AppResponse<AcademicPage<ExamSummaryResponse>>>,
        IRequestHandler<GetExamQuery, AppResponse<ExamDetailResponse>>,
        IRequestHandler<GetSchemeHistoryQuery, AppResponse<IReadOnlyList<SchemeResponse>>>
{
    public Task<AppResponse<ExamDetailResponse>> Handle(CreateExamCommand request, CancellationToken cancellationToken)
    {
        return AssessmentOutcome.RunAsync(async () =>
        {
            var body = request.Request;
            var offering = await OfferingAccessReader.ReadAsync(sender, body.CourseOfferingId, request.Actor.UserId, cancellationToken)
                .ConfigureAwait(false);

            if (offering is null)
            {
                return AppResponses.Failure<ExamDetailResponse>("Choose an existing course offering.");
            }

            if (!ExamAccessRules.Allows(request.Actor, offering, ExamCapability.Author))
            {
                return AssessmentOutcome.Forbidden<ExamDetailResponse>("Only the offering's lead or assistant lecturers can set its exams.");
            }

            var kind = AssessmentOutcome.ParseEnum<ExamKind>(body.Kind, "Choose a supported exam kind.");
            var exam = Exam.Create(offering.OfferingId, offering.TermId, body.Title, kind, body.Instructions, body.DurationMinutes, body.ScheduledOn);
            await unit.Exams.CreateAsync(exam, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Exam created.", exam.ToDetail(offering, request.Actor));
        });
    }

    public Task<AppResponse<ExamDetailResponse>> Handle(ChangeExamCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ExamId, ExamCapability.Author, exam =>
        {
            var target = request.TargetId ?? Guid.Empty;

            switch (request.Kind)
            {
                case ExamChangeKind.UpdateDetails:
                    var details = request.Details!;
                    exam.UpdateDetails(details.Title, AssessmentOutcome.ParseEnum<ExamKind>(details.Kind, "Choose a supported exam kind."),
                        details.Instructions, details.DurationMinutes, details.ScheduledOn);
                    return "Exam updated.";
                case ExamChangeKind.AddSection:
                    exam.AddSection(request.Section!.Title, request.Section.Instructions, request.Section.RequiredAnswers);
                    return "Section added.";
                case ExamChangeKind.UpdateSection:
                    exam.UpdateSection(target, request.Section!.Order, request.Section.Title, request.Section.Instructions,
                        request.Section.RequiredAnswers);
                    return "Section updated.";
                case ExamChangeKind.DeleteSection:
                    exam.RemoveSection(target);
                    return "Section removed.";
                case ExamChangeKind.AddQuestion:
                    exam.AddQuestion(target, request.Question!.ToDraft());
                    return "Question added.";
                case ExamChangeKind.UpdateQuestion:
                    exam.UpdateQuestion(target, request.Question!.ToDraft());
                    return "Question updated.";
                case ExamChangeKind.DeleteQuestion:
                    exam.RemoveQuestion(target);
                    return "Question removed.";
                case ExamChangeKind.SaveScheme:
                    exam.SaveDraftScheme(request.Scheme!.ToDraft(), request.Actor.UserId, clock.GetUtcNow());
                    return "Marking scheme saved.";
                default:
                    throw new AssessmentRuleException("Unsupported change.");
            }
        }, cancellationToken);
    }

    public Task<AppResponse<ExamDetailResponse>> Handle(ExamWorkflowCommand request, CancellationToken cancellationToken)
    {
        var capability = request.Action switch
        {
            ExamWorkflowAction.Approve or ExamWorkflowAction.RequestChanges => ExamCapability.Moderate,
            ExamWorkflowAction.Publish or ExamWorkflowAction.Archive => ExamCapability.Publish,
            _ => ExamCapability.Author
        };

        return ChangeAsync(request.Actor, request.ExamId, capability, exam =>
        {
            var now = clock.GetUtcNow();

            switch (request.Action)
            {
                case ExamWorkflowAction.Submit:
                    exam.SubmitForModeration(request.Actor.UserId, request.Comment, now);
                    return "Submitted for moderation.";
                case ExamWorkflowAction.Approve:
                    exam.Approve(request.Actor.UserId, request.Comment, now);
                    return "Exam approved.";
                case ExamWorkflowAction.RequestChanges:
                    exam.RequestChanges(request.Actor.UserId, request.Comment ?? string.Empty, now);
                    return "Returned for changes.";
                case ExamWorkflowAction.Publish:
                    exam.Publish(request.Actor.UserId, now);
                    return "Exam published.";
                default:
                    exam.Archive(request.Actor.UserId, request.Comment, now);
                    return "Exam archived.";
            }
        }, cancellationToken);
    }

    public Task<AppResponse<ExamDetailResponse>> Handle(ReviseSchemeCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ExamId, ExamCapability.Publish, exam =>
        {
            exam.ReviseScheme(request.Request.Scheme.ToDraft(), request.Request.Reason, request.Actor.UserId, clock.GetUtcNow());
            return $"Marking scheme version {exam.CurrentSchemeVersion} is now active.";
        }, cancellationToken);
    }

    public async Task<AppResponse<AcademicPage<ExamSummaryResponse>>> Handle(GetMyExamsQuery request, CancellationToken cancellationToken)
    {
        ExamStatus? status = Enum.TryParse<ExamStatus>(request.Status, true, out var parsed) ? parsed : null;
        var candidates = await unit.Exams.ListAsync(query =>
        {
            var filtered = query;

            if (status is { } wanted)
            {
                filtered = filtered.Where(item => item.Status == wanted);
            }

            if (request.OfferingId is { } offeringId)
            {
                filtered = filtered.Where(item => item.CourseOfferingId == offeringId);
            }

            return filtered.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
                .Select(item => new { item.Id, item.CourseOfferingId });
        }, cancellationToken).ConfigureAwait(false);

        var offerings = await OfferingAccessReader.ReadAsync(sender, candidates.Select(item => item.CourseOfferingId).Distinct().ToList(),
            request.Actor.UserId, cancellationToken).ConfigureAwait(false);

        // Offering roles live in AcademicRegistry, so access is checked before the page is cut. Only the page's exams load in full.
        var visible = candidates
            .Where(exam => ExamAccessRules.Allows(request.Actor, offerings.GetValueOrDefault(exam.CourseOfferingId), ExamCapability.View))
            .Select(exam => exam.Id)
            .ToList();

        var position = ListPaging.Resolve(request.Page, request.PageSize, visible.Count);
        var ids = visible.Skip(position.Skip).Take(position.PageSize).ToList();
        var exams = await unit.Exams.ListAsync(query => query.Where(item => ids.Contains(item.Id))
            .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id), cancellationToken).ConfigureAwait(false);

        var items = exams.Select(exam => exam.ToSummary(offerings.GetValueOrDefault(exam.CourseOfferingId))).ToList();
        return AppResponses.Success(new AcademicPage<ExamSummaryResponse>(items, visible.Count, position.Page, position.PageSize));
    }

    public async Task<AppResponse<ExamDetailResponse>> Handle(GetExamQuery request, CancellationToken cancellationToken)
    {
        var (exam, offering, problem) = await LoadAsync(request.Actor, request.ExamId, ExamCapability.View, cancellationToken).ConfigureAwait(false);
        return problem ?? AppResponses.Success(exam!.ToDetail(offering, request.Actor));
    }

    public async Task<AppResponse<IReadOnlyList<SchemeResponse>>> Handle(GetSchemeHistoryQuery request, CancellationToken cancellationToken)
    {
        var (exam, _, problem) = await LoadAsync(request.Actor, request.ExamId, ExamCapability.View, cancellationToken).ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<IReadOnlyList<SchemeResponse>>(problem.Error!);
        }

        IReadOnlyList<SchemeResponse> history = exam!.Schemes.OrderByDescending(scheme => scheme.Version).Select(scheme => scheme.ToResponse()).ToList();
        return AppResponses.Success(history);
    }

    private Task<AppResponse<ExamDetailResponse>> ChangeAsync(
        AssessmentActor actor,
        Guid examId,
        ExamCapability capability,
        Func<Exam, string> change,
        CancellationToken cancellationToken)
    {
        return AssessmentOutcome.RunAsync(async () =>
        {
            var (exam, offering, problem) = await LoadAsync(actor, examId, capability, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return problem;
            }

            var message = change(exam!);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(message, exam!.ToDetail(offering, actor));
        });
    }

    private async Task<(Exam? Exam, OfferingAccessResponse? Offering, AppResponse<ExamDetailResponse>? Problem)> LoadAsync(
        AssessmentActor actor,
        Guid examId,
        ExamCapability capability,
        CancellationToken cancellationToken)
    {
        var exam = await unit.Exams.LoadAsync(examId, cancellationToken).ConfigureAwait(false);

        if (exam is null)
        {
            return (null, null, AppResponses.NotFound<ExamDetailResponse>("Exam not found."));
        }

        var offering = await OfferingAccessReader.ReadAsync(sender, exam.CourseOfferingId, actor.UserId, cancellationToken).ConfigureAwait(false);

        if (!ExamAccessRules.Allows(actor, offering, ExamCapability.View))
        {
            return (null, null, AppResponses.NotFound<ExamDetailResponse>("Exam not found."));
        }

        if (!ExamAccessRules.Allows(actor, offering, capability))
        {
            return (null, null, AssessmentOutcome.Forbidden<ExamDetailResponse>(capability switch
            {
                ExamCapability.Moderate => "Only the offering's moderator or the head of department can moderate this exam.",
                ExamCapability.Publish => "Only the offering's lead lecturer or an exams officer can do this.",
                _ => "Only the offering's lead or assistant lecturers can edit this exam."
            }));
        }

        return (exam, offering, null);
    }
}

using LE.Application.Features.Assessment.Intake;
using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Common;

/// <summary>Loads batches with their row-level check and builds the read models shared by intake handlers.</summary>
internal static class IntakeViews
{
    public const string NotFoundMessage = "Batch not found.";

    public static async Task<(IntakeBatch? Batch, OfferingAccessResponse? Offering, AppError? Problem)> LoadBatchAsync(
        IIntakeUnitOfWork unit,
        ISender sender,
        IntakeActor actor,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        var batch = await unit.Batches.LoadAsync(batchId, cancellationToken).ConfigureAwait(false);

        if (batch is null)
        {
            return (null, null, AppError.NotFound(NotFoundMessage));
        }

        var offering = await IntakeOfferingReader.ReadAsync(sender, batch.CourseOfferingId, actor.UserId, cancellationToken).ConfigureAwait(false);

        // Batches on offerings the actor cannot take scripts for are hidden, matching Assessment's 404 rule.
        return IntakeAccessRules.Allows(actor, offering) ? (batch, offering, null) : (null, null, AppError.NotFound(NotFoundMessage));
    }

    public static async Task<IReadOnlyDictionary<Guid, string>> ExamTitlesAsync(ISender sender, IReadOnlyCollection<Guid> examIds, CancellationToken cancellationToken)
    {
        if (examIds.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var response = await sender.Send(new GetPublishedExamsForIntakeQuery(null, examIds), cancellationToken).ConfigureAwait(false);
        return (response.Data ?? []).ToDictionary(item => item.ExamId, item => item.Title);
    }

    public static Task<List<ScriptRow>> ScriptRowsAsync(IIntakeUnitOfWork unit, IReadOnlyCollection<Guid> batchIds, CancellationToken cancellationToken)
    {
        return unit.Scripts.ListAsync(query => query.Where(script => batchIds.Contains(script.BatchId))
            .OrderBy(script => script.UploadedAt).ThenBy(script => script.Id)
            .Select(script => new ScriptRow(script.Id, script.BatchId, script.FileName, script.Status, script.StatusDetail, script.StudentId,
                script.RegistrationNumber, script.MatchMethod, script.PageCount,
                script.Exceptions.Count(item => item.Status == IntakeExceptionStatus.Open), script.UploadedAt, script.SubmittedByStudentId, script.IsLate)),
            cancellationToken);
    }

    public static BatchSummaryResponse ToSummary(
        IntakeBatch batch,
        OfferingAccessResponse? offering,
        string? examTitle,
        IReadOnlyCollection<ScriptRow> scripts)
    {
        var active = scripts.Where(script => IntakeBatch.IsActiveStatus(script.Status)).ToList();
        return new BatchSummaryResponse(batch.Id, batch.ExamId, examTitle ?? "Exam", batch.CourseOfferingId, offering?.CourseCode ?? string.Empty,
            offering?.CourseTitle ?? string.Empty, offering?.TermName ?? string.Empty, offering?.GroupCode ?? string.Empty, batch.PaperKind.ToString(),
            batch.Venue, batch.SittingDate, batch.ExpectedScriptCount, active.Count, active.Sum(script => script.OpenExceptions),
            batch.Status.ToString(), batch.SchemeVersion, batch.Revision, batch.CreatedAt, batch.Source.ToString(), batch.OpensAt, batch.DueAt,
            batch.GraceMinutes);
    }

    public static async Task<BatchDetailResponse> BatchDetailAsync(
        IIntakeUnitOfWork unit,
        ISender sender,
        IntakeBatch batch,
        OfferingAccessResponse? offering,
        IntakeActor actor,
        CancellationToken cancellationToken)
    {
        var scripts = await ScriptRowsAsync(unit, [batch.Id], cancellationToken).ConfigureAwait(false);
        var roster = await IntakeOfferingReader.RosterAsync(sender, batch.CourseOfferingId, cancellationToken).ConfigureAwait(false);
        var titles = await ExamTitlesAsync(sender, [batch.ExamId], cancellationToken).ConfigureAwait(false);
        var students = roster.ToDictionary(item => item.StudentId);
        var active = scripts.Where(script => IntakeBatch.IsActiveStatus(script.Status)).ToList();
        // A student window counts a student as submitted from their own upload, before it is matched.
        var matched = active.Where(script => script.StudentId is not null).Select(script => script.StudentId!.Value)
            .Concat(active.Where(script => script.SubmittedByStudentId is not null).Select(script => script.SubmittedByStudentId!.Value)).ToHashSet();

        var missing = roster.Where(student => !matched.Contains(student.StudentId))
            .Select(student => new MissingStudentResponse(student.StudentId, student.RegistrationNumber, student.FullName)).ToList();

        var duplicates = active.Where(script => script.StudentId is not null).GroupBy(script => script.StudentId!.Value)
            .Where(group => group.Count() > 1)
            .Select(group => new DuplicateStudentResponse(group.Key, students.GetValueOrDefault(group.Key)?.RegistrationNumber ?? group.First().RegistrationNumber ?? string.Empty,
                students.GetValueOrDefault(group.Key)?.FullName ?? string.Empty, group.Select(script => script.Id).ToList()))
            .ToList();

        var checks = new BatchChecksResponse(batch.ExpectedScriptCount, active.Count, active.Count(script => script.Status == ScriptStatus.Ready),
            scripts.Count - active.Count, active.Sum(script => script.OpenExceptions), missing, duplicates);

        return new BatchDetailResponse(ToSummary(batch, offering, titles.GetValueOrDefault(batch.ExamId), scripts),
            scripts.Select(script => ToSummary(script, students)).ToList(), checks, Permissions(actor, batch));
    }

    public static async Task<ScriptDetailResponse> ScriptDetailAsync(
        ISender sender,
        Script script,
        IntakeBatch batch,
        IntakeActor actor,
        CancellationToken cancellationToken)
    {
        var roster = await IntakeOfferingReader.RosterAsync(sender, batch.CourseOfferingId, cancellationToken).ConfigureAwait(false);
        var students = roster.ToDictionary(item => item.StudentId);
        var row = new ScriptRow(script.Id, script.BatchId, script.FileName, script.Status, script.StatusDetail, script.StudentId, script.RegistrationNumber,
            script.MatchMethod, script.PageCount, script.OpenExceptions.Count(), script.UploadedAt, script.SubmittedByStudentId, script.IsLate);

        var pages = script.OrderedPages.Select(page => new ScriptPageResponse(page.PageNumber, page.QrPayloadVerified, page.QrStudentId, page.QrPage,
            page.ImageKey is not null)).ToList();

        var exam = (await sender.Send(new GetPublishedExamForIntakeQuery(batch.ExamId), cancellationToken).ConfigureAwait(false)).Data;
        var answers = InExamOrder(script.Answers, exam?.Anchors ?? [])
            .Select(answer => new TranscribedAnswerResponse(answer.Id, answer.QuestionId, answer.PartId, answer.Label, answer.Text, answer.Confidence,
                answer.Extractor, answer.PageRefs, answer.IsVerified, answer.IsCorrected)).ToList();

        var exceptions = script.Exceptions.OrderBy(item => item.RaisedAt).ThenBy(item => item.Id).Select(ToResponse).ToList();
        return new ScriptDetailResponse(ToSummary(row, students), pages, answers, exceptions, Permissions(actor, batch));
    }

    /// <summary>
    /// Answers in the exam's printed order. They are saved together, so their own timestamps and ids do not give it.
    /// An answer whose target is not on the exam goes last.
    /// </summary>
    public static IReadOnlyList<TranscribedAnswer> InExamOrder(IEnumerable<TranscribedAnswer> answers, IReadOnlyList<ExamAnchorResponse> anchors)
    {
        var positions = anchors.Select((anchor, index) => (Key: (anchor.QuestionId, anchor.PartId), Index: index))
            .Where(item => item.Key.QuestionId != Guid.Empty)
            .ToDictionary(item => item.Key, item => item.Index);

        return answers.OrderBy(answer => positions.GetValueOrDefault((answer.QuestionId, answer.PartId), int.MaxValue))
            .ThenBy(answer => answer.CreatedAt).ThenBy(answer => answer.Id).ToList();
    }

    public static IntakeExceptionResponse ToResponse(IntakeException item)
    {
        return new IntakeExceptionResponse(item.Id, item.ScriptId, item.BatchId, item.Kind.ToString(), item.Detail, item.Status.ToString(), item.AnswerId,
            item.RaisedAt, item.Resolution, item.ResolvedBy, item.ResolvedAt, item.ResolutionNote);
    }

    public static ScriptSummaryResponse ToSummary(ScriptRow script, IReadOnlyDictionary<Guid, RosterStudentResponse> students)
    {
        var student = (script.StudentId ?? script.SubmittedByStudentId) is { } id ? students.GetValueOrDefault(id) : null;
        return new ScriptSummaryResponse(script.Id, script.BatchId, script.FileName, script.Status.ToString(), script.StatusDetail, script.StudentId,
            script.RegistrationNumber ?? student?.RegistrationNumber, student?.FullName, script.MatchMethod?.ToString(), script.PageCount,
            script.OpenExceptions, script.UploadedAt, script.IsLate, script.SubmittedByStudentId is not null);
    }

    private static IntakePermissionsResponse Permissions(IntakeActor actor, IntakeBatch batch)
    {
        return new IntakePermissionsResponse(actor.CanUpload && batch.Status == IntakeBatchStatus.Open, actor.CanResolve,
            actor.CanManageWindows && batch.IsStudentWindow && batch.Status == IntakeBatchStatus.Open);
    }
}

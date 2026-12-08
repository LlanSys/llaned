using LE.Application.Features.AcademicRegistry.Reporting;
using LE.Application.Features.Assessment.Intake;
using LE.Application.Features.ControlPlane.Tenants.Queries;
using LE.Application.Features.Review.Reporting;
using LE.Domain.Features.Reporting.Common;
using LE.Domain.Features.Reporting.Contracts;
using LE.Domain.Features.Reporting.Results;
using LE.Domain.Features.Reporting.Settings.Entities;
using LE.Domain.Features.Reporting.Settings.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>Reads an offering's final marks from Review and works out every enrolled student's result.</summary>
internal static class MarksheetBuilder
{
    public static async Task<MarksheetDraft> BuildAsync(
        IReportingUnitOfWork unit,
        ISender sender,
        OfferingAccessResponse offering,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var offeringId = offering.OfferingId;
        var registry = Required(await sender.Send(new GetOfferingForReportingQuery(offeringId), cancellationToken).ConfigureAwait(false));
        var published = Required(await sender.Send(new GetPublishedExamsForIntakeQuery([offeringId]), cancellationToken).ConfigureAwait(false));
        var marks = Required(await sender.Send(new GetFinalMarksForOfferingQuery(offeringId), cancellationToken).ConfigureAwait(false)).ToLookup(mark => mark.StudentId);
        var workspace = await sender.Send(new ResolveWorkspaceQuery(null, tenantId), cancellationToken).ConfigureAwait(false);

        var excluded = (await unit.Exclusions.ListAsync(query => query.Where(item => item.CourseOfferingId == offeringId).Select(item => item.ExamId), cancellationToken)
            .ConfigureAwait(false)).ToHashSet();

        var weighting = await WeightingAsync(unit, offering, cancellationToken).ConfigureAwait(false);
        var scales = await unit.GradeScales.ListAsync(null, cancellationToken).ConfigureAwait(false);
        var catPercent = weighting?.CatPercent ?? WeightingRule.DefaultCatPercent;

        var exams = published
            .Select(exam => new MarksheetExam(exam.ExamId, exam.Title, exam.Kind))
            .OrderBy(exam => Kind(exam)).ThenBy(exam => exam.Title, StringComparer.OrdinalIgnoreCase).ThenBy(exam => exam.ExamId)
            .ToList();

        var included = exams.Where(exam => !excluded.Contains(exam.ExamId)).ToList();
        var counted = included.Select(exam => new ResultExam(exam.ExamId, exam.Title, Kind(exam))).ToList();
        var used = new SortedDictionary<string, MarksheetScale>(StringComparer.Ordinal);

        var rows = registry.Students
            .OrderBy(student => student.RegistrationNumber, StringComparer.OrdinalIgnoreCase).ThenBy(student => student.StudentId)
            .Select(student =>
            {
                var (name, scale) = ScaleFor(student, scales);
                used[name] = new MarksheetScale(name, scale.PassMark, scale.Bands);
                var result = ResultCalculator.Calculate(counted,
                    marks[student.StudentId].Select(mark => new ResultMark(mark.ExamId, mark.TotalMarks, mark.MaxMarks)).ToList(), catPercent, scale);

                return new MarksheetRow(student.RegistrationNumber, student.FullName, result.Cat, result.Exam, result.Supplementary, result.Total,
                    result.Grade, result.Status.ToString(), result.Note);
            })
            .ToList();

        var header = new MarksheetHeader(workspace.Data?.Name ?? string.Empty, registry.FacultyName, registry.DepartmentName, offering.CourseCode,
            offering.CourseTitle, offering.TermName, offering.GroupCode);

        return new MarksheetDraft(new MarksheetContent(header, new MarksheetResults(catPercent, included, [.. used.Values], rows)), exams, weighting);
    }

    private static async Task<WeightingRule?> WeightingAsync(IReportingUnitOfWork unit, OfferingAccessResponse offering, CancellationToken cancellationToken)
    {
        Guid[] targets = [Guid.Empty, offering.CourseId, offering.OfferingId];
        var rules = await unit.Weightings.ListAsync(query => query.Where(rule => targets.Contains(rule.TargetId)), cancellationToken).ConfigureAwait(false);
        return rules.OrderByDescending(rule => rule.Scope).FirstOrDefault();
    }

    private static (string Name, GradingScale Scale) ScaleFor(StudentForReporting student, List<GradeScale> scales)
    {
        var programme = student.ProgrammeId?.ToString("D");

        if (scales.Find(scale => scale.Scope == GradeScaleScope.Programme && scale.TargetKey == programme) is { } own)
        {
            return (student.ProgrammeName ?? own.TargetKey, own.Scale);
        }

        var level = student.ProgrammeLevel ?? GradingScale.DefaultLevel;
        return (level, scales.Find(scale => scale.Scope == GradeScaleScope.Level && scale.TargetKey == level)?.Scale ?? GradingScale.StartingFor(level));
    }

    private static ResultExamKind Kind(MarksheetExam exam)
    {
        return Enum.Parse<ResultExamKind>(exam.Kind);
    }

    /// <summary>A failed read must never look like missing marks.</summary>
    private static T Required<T>(AppResponse<T> response)
    {
        return response is { IsSuccess: true, Data: { } data } ? data : throw new ReportingRuleException("The marks could not be read. Please try again.");
    }
}

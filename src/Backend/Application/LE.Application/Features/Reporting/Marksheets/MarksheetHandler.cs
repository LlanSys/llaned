using System.Text.Json;
using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Application.Features.AcademicRegistry.Reporting;
using LE.Application.Features.Reporting.Common;
using LE.Domain.Features.Reporting.Common;
using LE.Domain.Features.Reporting.Contracts;
using LE.Domain.Features.Reporting.Marksheets.Entities;
using LE.Domain.Features.Reporting.Settings.Entities;
using LE.Domain.Features.Reporting.Settings.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using MediatR;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>Draft marksheets, choosing which exams count, and issuing.</summary>
internal sealed class MarksheetHandler(IReportingUnitOfWork unit, ISender sender, ICurrentTenantProvider tenant, TimeProvider clock)
    : IRequestHandler<GetMarksheetsQuery, AppResponse<IReadOnlyList<MarksheetSummaryResponse>>>,
        IRequestHandler<GetMarksheetQuery, AppResponse<MarksheetResponse>>,
        IRequestHandler<SetExamIncludedCommand, AppResponse<MarksheetResponse>>,
        IRequestHandler<IssueMarksheetCommand, AppResponse<MarksheetResponse>>
{
    public const string NotFound = "Marksheet not found.";

    public async Task<AppResponse<IReadOnlyList<MarksheetSummaryResponse>>> Handle(GetMarksheetsQuery request, CancellationToken cancellationToken)
    {
        var offerings = await sender.Send(new GetStaffOfferingsQuery(request.Actor.UserId, request.Actor.ManageAll), cancellationToken).ConfigureAwait(false);

        if (!offerings.IsSuccess || offerings.Data is null)
        {
            return AppResponses.Failure<IReadOnlyList<MarksheetSummaryResponse>>("The marksheets could not be loaded.");
        }

        var ids = offerings.Data.Select(offering => offering.OfferingId).ToList();
        var issued = (await unit.Issued.ListAsync(query => query.Where(item => ids.Contains(item.CourseOfferingId))
            .Select(item => new { item.CourseOfferingId, item.Version, item.IssuedAt }), cancellationToken).ConfigureAwait(false))
            .GroupBy(item => item.CourseOfferingId)
            .ToDictionary(group => group.Key, group => group.MaxBy(item => item.Version)!);

        IReadOnlyList<MarksheetSummaryResponse> result = offerings.Data
            .Where(offering => ReportingAccessRules.CanView(request.Actor, offering))
            .OrderByDescending(offering => offering.TermName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(offering => offering.CourseCode, StringComparer.OrdinalIgnoreCase)
            .ThenBy(offering => offering.GroupCode, StringComparer.OrdinalIgnoreCase)
            .Select(offering =>
            {
                var latest = issued.GetValueOrDefault(offering.OfferingId);
                return new MarksheetSummaryResponse(offering.OfferingId, offering.CourseCode, offering.CourseTitle, offering.TermId, offering.TermName,
                    offering.GroupCode, latest?.Version, latest?.IssuedAt);
            })
            .ToList();

        return AppResponses.Success(result);
    }

    public Task<AppResponse<MarksheetResponse>> Handle(GetMarksheetQuery request, CancellationToken cancellationToken)
    {
        return ReportingOutcome.RunAsync(async () =>
        {
            var offering = await OfferingAsync(sender, request.Actor, request.OfferingId, cancellationToken).ConfigureAwait(false);
            return offering is null
                ? AppResponses.NotFound<MarksheetResponse>(NotFound)
                : AppResponses.Success(await ViewAsync(request.Actor, offering, cancellationToken).ConfigureAwait(false));
        });
    }

    public Task<AppResponse<MarksheetResponse>> Handle(SetExamIncludedCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.OfferingId, async (offering, draft) =>
        {
            if (draft.Exams.All(exam => exam.ExamId != request.ExamId))
            {
                throw new ReportingRuleException("This exam is no longer published for the course.");
            }

            var existing = await unit.Exclusions.FirstOrDefaultAsync(
                item => item.CourseOfferingId == offering.OfferingId && item.ExamId == request.ExamId, cancellationToken).ConfigureAwait(false);

            if (request.Request.Included && existing is not null)
            {
                await unit.Exclusions.DeleteAsync(existing.Id, cancellationToken).ConfigureAwait(false);
            }
            else if (!request.Request.Included && existing is null)
            {
                await unit.Exclusions.CreateAsync(OfferingExamExclusion.Create(offering.OfferingId, request.ExamId), cancellationToken).ConfigureAwait(false);
            }
        }, cancellationToken);
    }

    public Task<AppResponse<MarksheetResponse>> Handle(IssueMarksheetCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.OfferingId, async (offering, draft) =>
        {
            var fingerprint = draft.Content.Results.Fingerprint();

            if (!string.Equals(fingerprint, request.Request.Fingerprint, StringComparison.Ordinal))
            {
                throw new ReportingConflictException("The marks changed since you opened this. Check them, then issue.");
            }

            if (draft.Content.Results.Rows.Count == 0)
            {
                throw new ReportingRuleException("This course has no enrolled students.");
            }

            if (draft.Content.Results.Rows.All(row => row.Total is null))
            {
                throw new ReportingRuleException("No student has a result yet.");
            }

            var issued = await IssuedAsync(offering.OfferingId, cancellationToken).ConfigureAwait(false);
            var latest = issued.Count > 0 ? issued[0] : null;

            if (latest?.Fingerprint == fingerprint)
            {
                throw new ReportingRuleException($"Version {latest.Version} already has these marks.");
            }

            await unit.Issued.CreateAsync(IssuedMarksheet.Create(offering.OfferingId, (latest?.Version ?? 0) + 1, request.Actor.UserId, clock.GetUtcNow(),
                fingerprint, JsonSerializer.Serialize(draft.Content)), cancellationToken).ConfigureAwait(false);
        }, cancellationToken);
    }

    /// <summary>The offering, or null when the user may not see its marksheet.</summary>
    internal static async Task<OfferingAccessResponse?> OfferingAsync(ISender sender, ReportingActor actor, Guid offeringId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetOfferingAccessQuery([offeringId], actor.UserId), cancellationToken).ConfigureAwait(false);
        var offering = response.Data?.FirstOrDefault();
        return ReportingAccessRules.CanView(actor, offering) ? offering : null;
    }

    private Task<AppResponse<MarksheetResponse>> ChangeAsync(
        ReportingActor actor,
        Guid offeringId,
        Func<OfferingAccessResponse, MarksheetDraft, Task> change,
        CancellationToken cancellationToken)
    {
        return ReportingOutcome.RunAsync(async () =>
        {
            var offering = await OfferingAsync(sender, actor, offeringId, cancellationToken).ConfigureAwait(false);

            if (offering is null)
            {
                return AppResponses.NotFound<MarksheetResponse>(NotFound);
            }

            if (!ReportingAccessRules.CanIssue(actor, offering))
            {
                return AppResponses.Failure<MarksheetResponse>(AppError.Forbidden("Only the lead lecturer or an exams officer can do this."));
            }

            var draft = await MarksheetBuilder.BuildAsync(unit, sender, offering, tenant.TenantId, cancellationToken).ConfigureAwait(false);
            await change(offering, draft).ConfigureAwait(false);
            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(await ViewAsync(actor, offering, cancellationToken).ConfigureAwait(false));
        });
    }

    private async Task<MarksheetResponse> ViewAsync(ReportingActor actor, OfferingAccessResponse offering, CancellationToken cancellationToken)
    {
        var draft = await MarksheetBuilder.BuildAsync(unit, sender, offering, tenant.TenantId, cancellationToken).ConfigureAwait(false);
        var issued = await IssuedAsync(offering.OfferingId, cancellationToken).ConfigureAwait(false);
        var results = draft.Content.Results;
        var fingerprint = results.Fingerprint();
        var included = results.Exams.Select(exam => exam.ExamId).ToHashSet();

        return new MarksheetResponse(offering.OfferingId, offering.CourseCode, offering.CourseTitle, offering.TermName, offering.GroupCode,
            results.CatPercent, (draft.Weighting?.Scope ?? WeightingScope.Workspace).ToString(), OwnWeighting(draft.Weighting, offering),
            draft.Exams.Select(exam => new MarksheetExamResponse(exam.ExamId, exam.Title, exam.Kind, included.Contains(exam.ExamId))).ToList(),
            results.Rows.Select(row => new MarksheetRowResponse(row.RegistrationNumber, row.FullName, row.Cat, row.Exam, row.Supplementary, row.Total,
                row.Grade, row.Status, row.Note)).ToList(),
            fingerprint, issued.Select(item => new IssuedMarksheetResponse(item.Version, item.IssuedAt)).ToList(),
            issued.Count > 0 && issued[0].Fingerprint != fingerprint, ReportingAccessRules.CanIssue(actor, offering), actor.CanChangeSettings,
            GradeDistribution.Of(results));
    }

    private static WeightingResponse? OwnWeighting(WeightingRule? rule, OfferingAccessResponse offering)
    {
        return rule?.Scope == WeightingScope.Offering
            ? new WeightingResponse(rule.Id, rule.Scope.ToString(), rule.TargetId, offering.CourseCode, rule.CatPercent, ReportingOutcome.VersionOf(rule))
            : null;
    }

    /// <summary>Issued versions without their content, newest first.</summary>
    private async Task<List<IssuedVersion>> IssuedAsync(Guid offeringId, CancellationToken cancellationToken)
    {
        return await unit.Issued.ListAsync(query => query.Where(item => item.CourseOfferingId == offeringId)
            .OrderByDescending(item => item.Version)
            .Select(item => new IssuedVersion(item.Version, item.IssuedAt, item.Fingerprint)), cancellationToken).ConfigureAwait(false);
    }

    private sealed record IssuedVersion(int Version, DateTimeOffset IssuedAt, string Fingerprint);
}

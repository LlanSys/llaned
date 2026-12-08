using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Application.Features.AcademicRegistry.Reporting;
using LE.Application.Features.Reporting.Common;
using LE.Domain.Features.Reporting.Common;
using LE.Domain.Features.Reporting.Contracts;
using LE.Domain.Features.Reporting.Results;
using LE.Domain.Features.Reporting.Settings.Entities;
using LE.Domain.Features.Reporting.Settings.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using MediatR;

namespace LE.Application.Features.Reporting.Settings;

/// <summary>The workspace's CAT weights and grade scales. Changing them changes drafts; issued marksheets keep theirs.</summary>
internal sealed class ReportingSettingsHandler(IReportingUnitOfWork unit, ISender sender)
    : IRequestHandler<GetReportingSettingsQuery, AppResponse<ReportingSettingsResponse>>,
        IRequestHandler<SaveWeightingCommand, AppResponse<ReportingSettingsResponse>>,
        IRequestHandler<RemoveWeightingCommand, AppResponse<ReportingSettingsResponse>>,
        IRequestHandler<SaveGradeScaleCommand, AppResponse<ReportingSettingsResponse>>,
        IRequestHandler<RemoveGradeScaleCommand, AppResponse<ReportingSettingsResponse>>
{
    public async Task<AppResponse<ReportingSettingsResponse>> Handle(GetReportingSettingsQuery request, CancellationToken cancellationToken)
    {
        return AppResponses.Success(await ViewAsync(cancellationToken).ConfigureAwait(false));
    }

    public Task<AppResponse<ReportingSettingsResponse>> Handle(SaveWeightingCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(async () =>
        {
            var scope = Enum.Parse<WeightingScope>(request.Request.Scope);
            var targetId = scope == WeightingScope.Workspace ? Guid.Empty : request.Request.TargetId ?? Guid.Empty;
            await EnsureTargetAsync(scope, targetId, cancellationToken).ConfigureAwait(false);

            var id = await unit.Weightings.FirstOrDefaultAsync(query => query.Where(rule => rule.Scope == scope && rule.TargetId == targetId).Select(rule => (Guid?)rule.Id),
                cancellationToken).ConfigureAwait(false);

            var existing = id is { } found ? await unit.Weightings.FindByIdAsync(found, cancellationToken).ConfigureAwait(false) : null;
            ReportingOutcome.EnsureVersion(existing, request.Request.RowVersion);

            if (existing is null)
            {
                await unit.Weightings.CreateAsync(WeightingRule.Create(scope, targetId, request.Request.CatPercent), cancellationToken).ConfigureAwait(false);
            }
            else
            {
                existing.Change(request.Request.CatPercent);
            }
        }, cancellationToken);
    }

    public Task<AppResponse<ReportingSettingsResponse>> Handle(RemoveWeightingCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(async () =>
        {
            if (await unit.Weightings.AnyAsync(rule => rule.Id == request.Id, cancellationToken).ConfigureAwait(false))
            {
                await unit.Weightings.DeleteAsync(request.Id, cancellationToken).ConfigureAwait(false);
            }
        }, cancellationToken);
    }

    public Task<AppResponse<ReportingSettingsResponse>> Handle(SaveGradeScaleCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(async () =>
        {
            var scope = Enum.Parse<GradeScaleScope>(request.Request.Scope);
            var key = await ScaleKeyAsync(scope, request.Request.TargetKey, cancellationToken).ConfigureAwait(false);
            var scale = new GradingScale(request.Request.PassMark, request.Request.Bands.Select(band => new GradeBand(band.Grade, band.MinMark)).ToList());

            var id = await unit.GradeScales.FirstOrDefaultAsync(query => query.Where(item => item.Scope == scope && item.TargetKey == key).Select(item => (Guid?)item.Id),
                cancellationToken).ConfigureAwait(false);

            var existing = id is { } found ? await unit.GradeScales.FindByIdAsync(found, cancellationToken).ConfigureAwait(false) : null;
            ReportingOutcome.EnsureVersion(existing, request.Request.RowVersion);

            if (existing is null)
            {
                await unit.GradeScales.CreateAsync(GradeScale.Create(scope, key, scale), cancellationToken).ConfigureAwait(false);
            }
            else
            {
                existing.Change(scale);
            }
        }, cancellationToken);
    }

    public Task<AppResponse<ReportingSettingsResponse>> Handle(RemoveGradeScaleCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(async () =>
        {
            if (await unit.GradeScales.AnyAsync(item => item.Id == request.Id, cancellationToken).ConfigureAwait(false))
            {
                await unit.GradeScales.DeleteAsync(request.Id, cancellationToken).ConfigureAwait(false);
            }
        }, cancellationToken);
    }

    private Task<AppResponse<ReportingSettingsResponse>> ChangeAsync(Func<Task> change, CancellationToken cancellationToken)
    {
        return ReportingOutcome.RunAsync(async () =>
        {
            await change().ConfigureAwait(false);
            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(await ViewAsync(cancellationToken).ConfigureAwait(false));
        });
    }

    private async Task EnsureTargetAsync(WeightingScope scope, Guid targetId, CancellationToken cancellationToken)
    {
        var exists = scope switch
        {
            WeightingScope.Course => (await TargetsAsync(cancellationToken).ConfigureAwait(false)).Courses.Any(course => course.Id == targetId),
            WeightingScope.Offering => (await sender.Send(new GetOfferingAccessQuery([targetId], string.Empty), cancellationToken).ConfigureAwait(false)).Data is { Count: > 0 },
            _ => true
        };

        if (!exists)
        {
            throw new ReportingRuleException("This course is no longer available.");
        }
    }

    private async Task<string> ScaleKeyAsync(GradeScaleScope scope, string targetKey, CancellationToken cancellationToken)
    {
        if (scope == GradeScaleScope.Level)
        {
            return GradingScale.Levels.Contains(targetKey) ? targetKey : throw new ReportingRuleException("This programme level is not available.");
        }

        var programmes = (await TargetsAsync(cancellationToken).ConfigureAwait(false)).Programmes;

        return Guid.TryParse(targetKey, out var id) && programmes.Any(programme => programme.Id == id)
            ? id.ToString("D")
            : throw new ReportingRuleException("This programme is no longer available.");
    }

    private async Task<ReportingTargets> TargetsAsync(CancellationToken cancellationToken)
    {
        return (await sender.Send(new GetReportingTargetsQuery(), cancellationToken).ConfigureAwait(false)).Data ?? new ReportingTargets([], []);
    }

    private async Task<ReportingSettingsResponse> ViewAsync(CancellationToken cancellationToken)
    {
        var targets = await TargetsAsync(cancellationToken).ConfigureAwait(false);
        var rules = await unit.Weightings.ListAsync(null, cancellationToken).ConfigureAwait(false);
        var scales = await unit.GradeScales.ListAsync(null, cancellationToken).ConfigureAwait(false);
        var workspace = rules.Find(rule => rule.Scope == WeightingScope.Workspace);
        var offeringIds = rules.Where(rule => rule.Scope == WeightingScope.Offering).Select(rule => rule.TargetId).ToList();
        var offerings = (await sender.Send(new GetOfferingAccessQuery(offeringIds, string.Empty), cancellationToken).ConfigureAwait(false)).Data ?? [];

        var labels = targets.Courses.ToDictionary(course => course.Id, Label);

        foreach (var offering in offerings)
        {
            labels[offering.OfferingId] = $"{offering.CourseCode} · {offering.TermName} · Group {offering.GroupCode}";
        }

        // A removed course keeps its weight in case it returns, but there is nothing to show.
        var weightings = rules.Where(rule => labels.ContainsKey(rule.TargetId))
            .Select(rule => new WeightingResponse(rule.Id, rule.Scope.ToString(), rule.TargetId, labels[rule.TargetId], rule.CatPercent, ReportingOutcome.VersionOf(rule)))
            .OrderBy(rule => rule.Label, StringComparer.OrdinalIgnoreCase).ToList();

        var levels = GradingScale.Levels.Select(level =>
        {
            var own = scales.Find(item => item.Scope == GradeScaleScope.Level && item.TargetKey == level);
            return Map(own, GradeScaleScope.Level, level, level, own?.Scale ?? GradingScale.StartingFor(level));
        });

        var programmes = targets.Programmes
            .Select(programme => (Programme: programme, Own: scales.Find(item => item.Scope == GradeScaleScope.Programme && item.TargetKey == programme.Id.ToString("D"))))
            .Where(item => item.Own is not null)
            .Select(item => Map(item.Own, GradeScaleScope.Programme, item.Own!.TargetKey, Label(item.Programme), item.Own.Scale));

        return new ReportingSettingsResponse(workspace?.CatPercent ?? WeightingRule.DefaultCatPercent, workspace is null ? null : ReportingOutcome.VersionOf(workspace),
            weightings, levels.Concat(programmes).ToList(), targets.Courses.Select(course => new ReportingTargetResponse(course.Id, Label(course))).ToList(),
            targets.Programmes.Select(programme => new ReportingTargetResponse(programme.Id, Label(programme))).ToList());
    }

    private static GradeScaleResponse Map(GradeScale? own, GradeScaleScope scope, string key, string label, GradingScale scale)
    {
        return new GradeScaleResponse(own?.Id, scope.ToString(), key, label, scale.PassMark,
            scale.Bands.Select(band => new GradeBandDto { Grade = band.Grade, MinMark = band.MinMark }).ToList(), own is null ? null : ReportingOutcome.VersionOf(own));
    }

    private static string Label(ReportingTarget target)
    {
        return $"{target.Code} · {target.Name}";
    }
}

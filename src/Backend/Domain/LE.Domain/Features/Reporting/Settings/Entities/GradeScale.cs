using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using LE.Domain.Features.Reporting.Common;
using LE.Domain.Features.Reporting.Results;
using LE.Domain.Features.Reporting.Settings.Enums;

namespace LE.Domain.Features.Reporting.Settings.Entities;

/// <summary>A workspace's own grade scale for a programme level or one programme. Without one, the starting scale applies.</summary>
public class GradeScale : ReportingEntity
{
    public const int TargetKeyMaxLength = 64;

    [SetsRequiredMembers]
    protected GradeScale()
    {
    }

    public GradeScaleScope Scope
    {
        get; private set;
    }

    /// <summary>The programme level's name, or the programme's id.</summary>
    public string TargetKey { get; private set; } = string.Empty;

    public int PassMark
    {
        get; private set;
    }
    public string BandsJson { get; private set; } = "[]";

    public GradingScale Scale => new(PassMark, JsonSerializer.Deserialize<IReadOnlyList<GradeBand>>(BandsJson) ?? []);

    public static GradeScale Create(GradeScaleScope scope, string targetKey, GradingScale scale)
    {
        if (string.IsNullOrWhiteSpace(targetKey) || targetKey.Length > TargetKeyMaxLength)
        {
            throw new ReportingRuleException("Choose what the grade scale applies to.");
        }

        var item = new GradeScale { Id = Guid.CreateVersion7(), Scope = scope, TargetKey = targetKey };
        item.Change(scale);
        return item;
    }

    public void Change(GradingScale scale)
    {
        ArgumentNullException.ThrowIfNull(scale);
        var checkedScale = GradingScale.Validate(scale);
        PassMark = checkedScale.PassMark;
        BandsJson = JsonSerializer.Serialize(checkedScale.Bands);
    }
}

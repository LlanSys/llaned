using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Reporting.Common;
using LE.Domain.Features.Reporting.Settings.Enums;

namespace LE.Domain.Features.Reporting.Settings.Entities;

/// <summary>How much of a course's total comes from its CATs. The main exam makes up the rest.</summary>
public class WeightingRule : ReportingEntity
{
    public const int DefaultCatPercent = 30;

    [SetsRequiredMembers]
    protected WeightingRule()
    {
    }

    public WeightingScope Scope
    {
        get; private set;
    }

    /// <summary>The course or offering; empty for the workspace.</summary>
    public Guid TargetId
    {
        get; private set;
    }
    public int CatPercent
    {
        get; private set;
    }

    public static WeightingRule Create(WeightingScope scope, Guid targetId, int catPercent)
    {
        if (scope == WeightingScope.Workspace != (targetId == Guid.Empty))
        {
            throw new ReportingRuleException("Choose what the weights apply to.");
        }

        var rule = new WeightingRule { Id = Guid.CreateVersion7(), Scope = scope, TargetId = targetId };
        rule.Change(catPercent);
        return rule;
    }

    public void Change(int catPercent)
    {
        if (catPercent is < 0 or > 100)
        {
            throw new ReportingRuleException("The CAT weight must be between 0 and 100.");
        }

        CatPercent = catPercent;
    }
}

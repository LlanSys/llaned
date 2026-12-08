namespace LE.Domain.Features.Reporting.Settings.Enums;

/// <summary>What a CAT weight applies to. The narrowest one wins: offering, then course, then workspace.</summary>
public enum WeightingScope
{
    Workspace = 1,
    Course = 2,
    Offering = 3
}

namespace LE.Application.Features.AcademicRegistry.Rosters.Contracts;

/// <summary>Parsed roster rows, or the reason the whole file was refused.</summary>
public sealed record RosterParseResult(IReadOnlyList<RosterFileRow> Rows, string? Error)
{
    public static RosterParseResult Refused(string error)
    {
        return new RosterParseResult([], error);
    }
}

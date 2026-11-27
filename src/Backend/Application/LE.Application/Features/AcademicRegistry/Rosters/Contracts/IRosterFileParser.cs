namespace LE.Application.Features.AcademicRegistry.Rosters.Contracts;

/// <summary>Reads an uploaded roster file into rows. File-level problems are returned, never thrown.</summary>
public interface IRosterFileParser
{
    Task<RosterParseResult> ParseAsync(Stream content, CancellationToken cancellationToken);
}

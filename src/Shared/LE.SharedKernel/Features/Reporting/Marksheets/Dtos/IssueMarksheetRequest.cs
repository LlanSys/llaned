namespace LE.SharedKernel.Features.Reporting.Marksheets.Dtos;

/// <summary>Issues the results the user is looking at. If they have changed since, nothing is issued.</summary>
public sealed class IssueMarksheetRequest
{
    public string Fingerprint { get; set; } = string.Empty;
}

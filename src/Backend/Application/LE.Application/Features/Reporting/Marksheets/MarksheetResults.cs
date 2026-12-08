using System.Security.Cryptography;
using System.Text.Json;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>The marks, and the weights, exams and grade scales behind them.</summary>
public sealed record MarksheetResults(
    int CatPercent,
    IReadOnlyList<MarksheetExam> Exams,
    IReadOnlyList<MarksheetScale> Scales,
    IReadOnlyList<MarksheetRow> Rows)
{
    /// <summary>The same for the same results, so a changed mark, weight or scale shows an issued copy is out of date.</summary>
    public string Fingerprint()
    {
        return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(this)));
    }
}

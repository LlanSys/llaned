using System.Globalization;
using System.Net;
using System.Text;
using LE.Application.Features.Reporting.Marksheets;

namespace LE.Infrastructure.Features.Reporting;

/// <summary>The marksheet as HTML, for IronPDF. Every value is encoded.</summary>
internal static class MarksheetHtml
{
    /// <summary>How every report page starts.</summary>
    public const string Start = """
        <!DOCTYPE html><html><head><meta charset="utf-8"><style>
        body { font: 9pt "Liberation Sans", Arial, sans-serif; margin: 0; }
        h1, h2, .center { text-align: center; margin: 4pt 0; } h1 { font-size: 15pt; } h2 { font-size: 12pt; }
        table { border-collapse: collapse; width: 100%; margin-top: 8pt; } thead { display: table-header-group; }
        th, td { border: 0.5pt solid #000; padding: 3pt; text-align: left; } th { background: #eee; } tr, .keep { break-inside: avoid; }
        .draft { position: fixed; top: 40%; width: 100%; text-align: center; font-size: 140pt; font-weight: bold; color: #e8e8e8; z-index: -1; }
        .sign { display: flex; gap: 8pt; margin-top: 24pt; } .sign i { flex: 1; border-bottom: 0.5pt solid #000; } .sign b { font-weight: normal; width: 110pt; }
        </style></head><body>
        """;

    public static string Body(MarksheetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var header = document.Content.Header;
        var results = document.Content.Results;
        var html = new StringBuilder(Start);

        if (document.IsDraft)
        {
            html.Append("<div class=\"draft\">DRAFT</div>");
        }

        html.Append(CultureInfo.InvariantCulture, $"<h1>{Text(header.University)}</h1>");
        html.Append(CultureInfo.InvariantCulture,
            $"<div class=\"center\">{Text(string.Join(" · ", new[] { header.FacultyName, header.DepartmentName }.Where(name => name.Length > 0)))}</div>");

        html.Append(CultureInfo.InvariantCulture, $"<h2>{(document.IsDraft ? "DRAFT MARKSHEET" : "MARKSHEET")}</h2>");
        html.Append(CultureInfo.InvariantCulture, $"<div><strong>{Text($"{header.CourseCode} · {header.CourseTitle}")}</strong></div>");
        html.Append(CultureInfo.InvariantCulture, $"<div>{Text($"{header.TermName} · Group {header.GroupCode}")}</div>");
        html.Append("<table><thead><tr>");
        Cells(html, "th", ["No.", "Registration No.", "Name", $"CAT /{results.CatPercent}", $"Exam /{100 - results.CatPercent}", "Total", "Grade", "Remarks"]);
        html.Append("</tr></thead><tbody>");

        for (var index = 0; index < results.Rows.Count; index++)
        {
            var row = results.Rows[index];
            html.Append("<tr>");
            Cells(html, "td", [(index + 1).ToString(CultureInfo.InvariantCulture), row.RegistrationNumber, row.FullName, MarksheetTables.Mark(row.Cat),
                MarksheetTables.Mark(row.Exam), MarksheetTables.Mark(row.Total), row.Grade ?? "-", row.Note ?? row.Status]);

            html.Append("</tr>");
        }

        html.Append("</tbody></table><div class=\"keep\"><p><strong>Summary</strong></p>");

        foreach (var line in MarksheetTables.Summary(results))
        {
            html.Append(CultureInfo.InvariantCulture, $"<div>{Text(line)}</div>");
        }

        html.Append("</div><div class=\"keep\">");

        Signatures(html, MarksheetTables.Signatories);
        return html.Append("</div></body></html>").ToString();
    }

    public static string Footer(MarksheetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return Footer(MarksheetTables.Footer(document));
    }

    /// <summary>IronPDF fills in the page numbers.</summary>
    public static string Footer(string text)
    {
        return $$"""
            <div style="font: 8pt 'Liberation Sans', Arial, sans-serif; display: flex; justify-content: space-between; padding-bottom: 8mm">
            <span>{{Text(text)}}</span><span>Page {page} of {total-pages}</span></div>
            """;
    }

    public static void Signatures(StringBuilder html, IReadOnlyList<string> signatories)
    {
        foreach (var signatory in signatories)
        {
            html.Append(CultureInfo.InvariantCulture, $"<div class=\"sign\"><b>{Text(signatory)}</b><i></i>Signature<i></i>Date<i></i></div>");
        }
    }

    public static void Cells(StringBuilder html, string tag, IReadOnlyList<string> values)
    {
        foreach (var value in values)
        {
            html.Append(CultureInfo.InvariantCulture, $"<{tag}>{Text(value)}</{tag}>");
        }
    }

    public static string Text(string value)
    {
        return WebUtility.HtmlEncode(value);
    }
}

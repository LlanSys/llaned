using System.Globalization;
using System.Text;
using LE.Application.Features.Reporting.Contracts;

namespace LE.Infrastructure.Features.Reporting;

/// <summary>A report as HTML, for IronPDF. Every value is encoded.</summary>
internal static class ReportHtml
{
    public static string Body(ReportDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var html = new StringBuilder(MarksheetHtml.Start);
        html.Append(CultureInfo.InvariantCulture, $"<h1>{MarksheetHtml.Text(document.University)}</h1><h2>{MarksheetHtml.Text(document.Title)}</h2>");
        Lines(html, document.Lines);

        foreach (var table in document.Tables)
        {
            if (table.Heading is { } heading)
            {
                html.Append(CultureInfo.InvariantCulture, $"<p style=\"break-after: avoid\"><strong>{MarksheetHtml.Text(heading)}</strong></p>");
            }

            html.Append("<table><colgroup>");
            var total = table.Columns.Sum(column => column.Weight);

            foreach (var column in table.Columns)
            {
                html.Append(CultureInfo.InvariantCulture, $"<col style=\"width:{100.0 * column.Weight / total:0.##}%\">");
            }

            html.Append("</colgroup><thead><tr>");
            MarksheetHtml.Cells(html, "th", table.Columns.Select(column => column.Heading).ToList());
            html.Append("</tr></thead><tbody>");

            foreach (var row in table.Rows)
            {
                html.Append("<tr>");
                MarksheetHtml.Cells(html, "td", row);
                html.Append("</tr>");
            }

            html.Append("</tbody></table>");
        }

        html.Append("<div class=\"keep\"><br>");
        Lines(html, document.Notes);
        html.Append("</div><div class=\"keep\">");
        MarksheetHtml.Signatures(html, document.Signatories);
        return html.Append("</div></body></html>").ToString();
    }

    private static void Lines(StringBuilder html, IReadOnlyList<string> lines)
    {
        foreach (var line in lines)
        {
            html.Append(CultureInfo.InvariantCulture, $"<div>{MarksheetHtml.Text(line)}</div>");
        }
    }
}

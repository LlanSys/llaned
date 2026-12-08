using System.Globalization;
using LE.Application.Features.Reporting.Contracts;
using LE.Application.Features.Reporting.Marksheets;
using LE.Infrastructure.Utilities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LE.Infrastructure.Features.Reporting;

/// <summary>The printed marksheet: names, marks, a grade summary and signature lines. A draft says so across every page.</summary>
internal sealed class QuestPdfMarksheetRenderer : IMarksheetPdfRenderer
{
    private static readonly string[] Signatories = ["Examiner", "Department Chair", "External Examiner"];

    public byte[] Render(MarksheetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var pdf = Document.Create(container => container.Page(page => Compose(page, document)));

        // Skia must not run alongside PDFium; see NativePdfLock.
        lock (NativePdfLock.Instance)
        {
            return pdf.GeneratePdf();
        }
    }

    private static void Compose(PageDescriptor page, MarksheetDocument document)
    {
        var header = document.Content.Header;
        var results = document.Content.Results;

        page.Size(PageSizes.A4);
        page.Margin(36);
        page.DefaultTextStyle(text => text.FontSize(9));

        if (document.IsDraft)
        {
            page.Background().AlignCenter().AlignMiddle().Text("DRAFT").FontSize(140).Bold().FontColor(Colors.Grey.Lighten3);
        }

        page.Header().PaddingBottom(10).Column(column =>
        {
            column.Item().AlignCenter().Text(header.University).Bold().FontSize(15);
            column.Item().AlignCenter().Text(string.Join(" · ", new[] { header.FacultyName, header.DepartmentName }.Where(name => name.Length > 0)));
            column.Item().PaddingTop(6).AlignCenter().Text(document.IsDraft ? "DRAFT MARKSHEET" : "MARKSHEET").SemiBold().FontSize(12);
            column.Item().PaddingTop(6).Text($"{header.CourseCode} · {header.CourseTitle}").SemiBold().FontSize(11);
            column.Item().Text($"{header.TermName} · Group {header.GroupCode}");
        });

        page.Content().Column(column =>
        {
            column.Spacing(10);
            column.Item().Table(table => Marks(table, results));
            column.Item().ShowEntire().Element(container => Summary(container, results));
            column.Item().ShowEntire().PaddingTop(20).Element(Signatures);
        });

        page.Footer().PaddingTop(8).Row(row =>
        {
            row.RelativeItem().Text(document.Version is { } version ? $"Version {version} · Issued {document.IssuedOn}" : "Draft: not for official use").FontSize(8);
            row.RelativeItem().AlignRight().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(8));
                text.Span("Page ");
                text.CurrentPageNumber();
                text.Span(" of ");
                text.TotalPages();
            });
        });
    }

    private static void Marks(TableDescriptor table, MarksheetResults results)
    {
        table.ColumnsDefinition(columns =>
        {
            columns.ConstantColumn(24);
            columns.RelativeColumn(3);
            columns.RelativeColumn(4);
            columns.ConstantColumn(46);
            columns.ConstantColumn(50);
            columns.ConstantColumn(38);
            columns.ConstantColumn(58);
            columns.RelativeColumn(3);
        });

        table.Header(header =>
        {
            foreach (var heading in new[] { "No.", "Registration No.", "Name", $"CAT /{results.CatPercent}", $"Exam /{100 - results.CatPercent}", "Total", "Grade", "Remarks" })
            {
                header.Cell().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(3).Text(heading).SemiBold();
            }
        });

        for (var index = 0; index < results.Rows.Count; index++)
        {
            var row = results.Rows[index];

            foreach (var value in new[]
            {
                (index + 1).ToString(CultureInfo.InvariantCulture), row.RegistrationNumber, row.FullName, Mark(row.Cat), Mark(row.Exam), Mark(row.Total),
                row.Grade ?? "-", row.Note ?? row.Status
            })
            {
                table.Cell().Border(0.5f).Padding(3).Text(value);
            }
        }
    }

    private static void Summary(IContainer container, MarksheetResults results)
    {
        container.Column(column =>
        {
            column.Spacing(2);
            column.Item().Text("Summary").SemiBold();
            var grades = results.Rows.Where(row => row.Grade is not null).GroupBy(row => row.Grade!).ToDictionary(group => group.Key, group => group.Count());

            // Highest grade first, following the scales the students were graded on.
            var order = results.Scales.SelectMany(scale => scale.Bands).OrderByDescending(band => band.MinMark).Select(band => band.Grade).Distinct();
            var counts = order.Where(grades.ContainsKey).Select(grade => $"{grade}: {grades[grade]}").ToList();
            var ungraded = results.Rows.Count(row => row.Grade is null);

            if (ungraded > 0)
            {
                counts.Add($"No grade: {ungraded}");
            }

            column.Item().Text($"Students: {results.Rows.Count}   {string.Join("   ", counts)}");
            column.Item().Text($"Exams counted: {string.Join(", ", results.Exams.Select(exam => exam.Title))}").FontSize(8);

            foreach (var scale in results.Scales)
            {
                column.Item().Text($"Grades ({scale.Name}): {MarksheetTables.Describe(scale)}").FontSize(8);
            }
        });
    }

    private static void Signatures(IContainer container)
    {
        container.Column(column =>
        {
            foreach (var signatory in Signatories)
            {
                column.Item().PaddingTop(22).Row(row =>
                {
                    row.ConstantItem(110).Text(signatory);
                    row.RelativeItem(3).BorderBottom(0.5f);
                    row.ConstantItem(70).AlignCenter().Text("Signature");
                    row.RelativeItem(2).BorderBottom(0.5f);
                    row.ConstantItem(44).AlignCenter().Text("Date");
                    row.RelativeItem().BorderBottom(0.5f);
                });
            }
        });
    }

    private static string Mark(decimal? value)
    {
        return value?.ToString("0.##", CultureInfo.InvariantCulture) ?? "-";
    }
}

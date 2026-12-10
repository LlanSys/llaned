using LE.Application.Features.Reporting.Contracts;
using LE.Infrastructure.Utilities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace LE.Infrastructure.Features.Reporting;

/// <summary>Prints consolidated marksheets and transcripts.</summary>
internal sealed class QuestPdfReportRenderer : IReportPdfRenderer
{
    public byte[] Render(ReportDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var pdf = Document.Create(container => container.Page(page => Compose(page, document)));

        // Skia must not run alongside PDFium; see NativePdfLock.
        lock (NativePdfLock.Instance)
        {
            return pdf.GeneratePdf();
        }
    }

    private static void Compose(PageDescriptor page, ReportDocument document)
    {
        page.Size(document.Landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
        page.Margin(36);
        page.DefaultTextStyle(text => text.FontSize(9));

        page.Header().PaddingBottom(10).Column(column =>
        {
            column.Item().AlignCenter().Text(document.University).Bold().FontSize(15);
            column.Item().PaddingVertical(6).AlignCenter().Text(document.Title).SemiBold().FontSize(12);

            foreach (var line in document.Lines)
            {
                column.Item().Text(line);
            }
        });

        page.Content().Column(column =>
        {
            column.Spacing(10);

            foreach (var table in document.Tables)
            {
                if (table.Heading is { } heading)
                {
                    column.Item().EnsureSpace(60).Text(heading).SemiBold().FontSize(11);
                }

                column.Item().Table(descriptor => Fill(descriptor, table));
            }

            column.Item().ShowEntire().Column(notes =>
            {
                foreach (var note in document.Notes)
                {
                    notes.Item().Text(note).FontSize(8);
                }
            });

            column.Item().ShowEntire().PaddingTop(20).Element(container => QuestPdfMarksheetRenderer.Signatures(container, document.Signatories));
        });

        page.Footer().PaddingTop(8).Element(container => QuestPdfMarksheetRenderer.Footer(container, document.Footer));
    }

    private static void Fill(TableDescriptor descriptor, ReportTable table)
    {
        descriptor.ColumnsDefinition(columns =>
        {
            foreach (var column in table.Columns)
            {
                columns.RelativeColumn(column.Weight);
            }
        });

        descriptor.Header(header =>
        {
            foreach (var column in table.Columns)
            {
                header.Cell().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(3).Text(column.Heading).SemiBold();
            }
        });

        foreach (var value in table.Rows.SelectMany(row => row))
        {
            descriptor.Cell().Border(0.5f).Padding(3).Text(value);
        }
    }
}

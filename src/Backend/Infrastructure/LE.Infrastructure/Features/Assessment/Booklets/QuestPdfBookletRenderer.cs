using System.Globalization;
using LE.Application.Features.Assessment.Booklets.Contracts;
using LE.Infrastructure.Utilities;
using QRCoder;
using QuestPDF.Elements;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LE.Infrastructure.Features.Assessment.Booklets;

/// <summary>
/// One document per student, merged with per-student page numbers. Every page carries a QR signed for that
/// student and page, plus the page number; the cover repeats the student, course, exam and instructions.
/// </summary>
public sealed class QuestPdfBookletRenderer(IBookletQrSigner signer) : IExamBookletRenderer
{
    public byte[] Render(BookletDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var documents = document.Students.Select(student => (IDocument)Document.Create(container => Compose(container, document, student))).ToList();

        // Skia must not run alongside PDFium; see NativePdfLock.
        lock (NativePdfLock.Instance)
        {
            return Document.Merge(documents).UseOriginalPageNumbers().GeneratePdf();
        }
    }

    private void Compose(IDocumentContainer container, BookletDocument document, BookletStudent student)
    {
        container.Page(page =>
        {
            Setup(page, document, student);
            page.Content().Column(column =>
            {
                column.Spacing(8);
                column.Item().Text($"{document.CourseCode} · {document.CourseTitle}").SemiBold().FontSize(16);
                column.Item().Text(document.ExamTitle).FontSize(14);
                column.Item().Text($"{document.TermName} · Group {document.GroupCode} · {Kind(document.ExamKind)}");
                column.Item().Text($"Duration: {document.DurationMinutes} minutes · Total marks: {Marks(document.TotalMarks)}"
                    + (document.ScheduledOn is null ? string.Empty : $" · Date: {document.ScheduledOn}"));

                column.Item().PaddingTop(16).Border(1).Padding(10).Column(box =>
                {
                    box.Item().Text("Candidate").SemiBold();
                    box.Item().Text($"Registration number: {student.RegistrationNumber}");
                    box.Item().Text($"Name: {student.FullName}");
                });

                if (!string.IsNullOrWhiteSpace(document.Instructions))
                {
                    column.Item().PaddingTop(12).Text("Instructions").SemiBold();
                    column.Item().Text(document.Instructions);
                }

                column.Item().PaddingTop(12).Text("Write only in the spaces provided. Do not write over the QR codes.").Italic();
            });
        });

        container.Page(page =>
        {
            Setup(page, document, student);
            page.Content().Column(column =>
            {
                column.Spacing(6);

                foreach (var section in document.Sections)
                {
                    column.Item().PaddingTop(8).Text(section.Title).SemiBold().FontSize(13);

                    if (section.RequiredAnswers is { } required)
                    {
                        column.Item().Text($"Answer any {required} of the {section.QuestionCount} questions in this section.").Italic();
                    }

                    if (!string.IsNullOrWhiteSpace(section.Instructions))
                    {
                        column.Item().Text(section.Instructions);
                    }

                    foreach (var question in section.Questions)
                    {
                        Question(column, question, 0);
                    }
                }
            });
        });
    }

    private void Setup(PageDescriptor page, BookletDocument document, BookletStudent student)
    {
        page.Size(PageSizes.A4);
        page.Margin(36);
        page.DefaultTextStyle(text => text.FontSize(10));
        page.Header().Row(row =>
        {
            row.RelativeItem().Column(column =>
            {
                column.Item().Text($"{document.CourseCode} · {document.ExamTitle}").SemiBold();
                column.Item().Text($"{student.RegistrationNumber} · {student.FullName}").FontSize(9);
            });

            row.ConstantItem(64).Dynamic(new PageQr(signer, document, student, 64));
        });

        page.Footer().AlignCenter().Text(text =>
        {
            text.Span("Page ");
            text.CurrentPageNumber();
            text.Span(" of ");
            text.TotalPages();
        });
    }

    private static void Question(ColumnDescriptor column, BookletQuestion question, int depth)
    {
        column.Item().PaddingLeft(depth * 14).PaddingTop(6).Row(row =>
        {
            row.RelativeItem().Text(text =>
            {
                text.Span(question.Label + " ").SemiBold();
                text.Span(question.Stem);
            });

            row.ConstantItem(60).AlignRight().Text($"[{Marks(question.Marks)}]");
        });

        foreach (var option in question.Options)
        {
            column.Item().PaddingLeft(depth * 14 + 16).Text("[   ] " + option);
        }

        if (question.Type == "TrueFalse")
        {
            column.Item().PaddingLeft(depth * 14 + 16).Text("[   ] True      [   ] False");
        }

        for (var line = 0; line < question.AnswerLines; line++)
        {
            column.Item().PaddingLeft(depth * 14 + 16).Height(18).BorderBottom(0.5f).BorderColor(Colors.Grey.Medium);
        }

        foreach (var part in question.Parts)
        {
            Question(column, part, depth + 1);
        }
    }

    private static string Kind(string kind)
    {
        return kind switch
        {
            "Cat" => "CAT",
            "MainExam" => "Main exam",
            _ => kind
        };
    }

    private static string Marks(decimal marks)
    {
        return marks.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private sealed class PageQr(IBookletQrSigner signer, BookletDocument document, BookletStudent student, float size) : IDynamicComponent
    {
        public DynamicComponentComposeResult Compose(DynamicContext context)
        {
            var text = signer.Sign(new BookletQrPayload(document.TenantShort, document.ExamId, document.SchemeVersion, student.StudentId, context.PageNumber));
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
            using var qr = new PngByteQRCode(data);
            var png = qr.GetGraphic(6);
            var element = context.CreateElement(container => container.Width(size).Height(size).Image(png));
            return new DynamicComponentComposeResult { Content = element, HasMoreContent = false };
        }
    }
}

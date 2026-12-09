using LE.Application.Features.Assessment.Booklets;
using LE.Application.Features.Assessment.Booklets.Contracts;
using LE.Application.Features.Intake.Contracts;
using LE.Domain.Features.Assessment.Questions.Enums;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.Documents;
using LE.Infrastructure.Features.Assessment.Booklets;
using LE.Infrastructure.Features.Intake.Extraction;
using LE.Infrastructure.Features.Intake.Reading;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using Microsoft.Extensions.Options;
using QuestPDF.Infrastructure;

namespace LE.Tests.Unit.Features.Intake;

/// <summary>Phase 2 follow-ups proved end to end: booklet QR codes decode from a rendered PDF, and answer space grows with marks.</summary>
[Collection(LE.Tests.Unit.TestFixtures.NativePdfCollection.Name)]
public class BookletReadingTests
{
    private protected virtual IScriptPageReader Pages { get; } = new PdfiumPageReader();

    private protected virtual IQrReader Qr { get; } = new ZXingQrReader();

    private static readonly HmacBookletQrSigner Signer = new(Options.Create(new AssessmentBookletSettings
    {
        QrSigningKey = "unit-test-booklet-signing-key-0123456789"
    }));

    [Theory]
    [InlineData(QuestionType.ShortText, 1, 2)]
    [InlineData(QuestionType.ShortText, 2.5, 3)]
    [InlineData(QuestionType.ShortText, 5, 5)]
    [InlineData(QuestionType.ShortText, 20, 8)]
    [InlineData(QuestionType.Numeric, 10, 2)]
    [InlineData(QuestionType.Mcq, 4, 0)]
    [InlineData(QuestionType.Essay, 10, 20)]
    public void AnswerSpaceGrowsWithMarks(QuestionType type, double marks, int lines)
    {
        Assert.Equal(lines, GetExamBookletHandler.AnswerLines(type, (decimal)marks));
    }

    [Fact]
    public void RenderedBookletQrCodesDecodeAndVerifyForEveryPage()
    {
        var (document, students) = Booklet();
        var pdf = new QuestPdfBookletRenderer(Signer).Render(document);

        var pages = new ScriptPdfReader(Pages, Qr).Read(pdf, 200, 40);

        Assert.True(pages.Count >= 4);
        var payloads = pages.Select(page => page.QrText is null ? null : Signer.Verify(page.QrText)).ToList();
        Assert.All(payloads, Assert.NotNull);
        Assert.All(payloads, payload => Assert.Equal(document.ExamId, payload!.ExamId));
        Assert.Equal(students[0], payloads[0]!.StudentId);
        Assert.Equal(1, payloads[0]!.Page);
        Assert.Equal(students[1], payloads[^1]!.StudentId);

        var secondStart = payloads.FindIndex(payload => payload!.StudentId == students[1]);
        Assert.True(secondStart > 0);
        Assert.Equal(1, payloads[secondStart]!.Page);
        Assert.Equal(Enumerable.Range(1, secondStart), payloads.Take(secondStart).Select(payload => payload!.Page));
        Assert.All(pages, page => Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, page.Png[..4]));
    }

    [Fact]
    public async Task TypedBookletsAreSegmentedFromTheirTextLayer()
    {
        var (document, _) = Booklet();
        var pdf = new QuestPdfBookletRenderer(Signer).Render(document with
        {
            Students = [document.Students[0]]
        });

        var pages = new ScriptPdfReader(Pages, Qr).Read(pdf, 100, 40);
        var anchors = new List<ExamAnchorResponse>
        {
            new(Guid.Empty, null, "", "", "Section A", "Section", false, 0, []),
            new(Guid.CreateVersion7(), null, "1", "1", "Explain recursion.", "Essay", true, 0, []),
            new(Guid.CreateVersion7(), null, "2", "2", "Pick one.", "Mcq", true, 0, ["A", "B"])
        };

        var input = new ScriptExtractionInput(pdf, pages.Select(page => new ScriptPageContent(page.PageNumber, page.TextLayer, page.Png)).ToList(), anchors);
        var result = await new PdfTextExtractor().ExtractAsync(input, CancellationToken.None);

        Assert.Equal("PdfText", result.Extractor);
        Assert.Equal(2, result.Answers.Count);
        Assert.All(result.Answers, answer =>
        {
            Assert.Equal(1m, answer.Confidence);
            Assert.Equal(string.Empty, answer.Text);
        });
    }

    [Fact]
    public void AutoProviderPrefersIronOcrThenAzureThenPdfText()
    {
        Assert.Equal(IntakeExtractionProvider.PdfText, ScriptExtractorRouter.Resolve(new IntakeExtractionSettings()));
        Assert.Equal(IntakeExtractionProvider.IronOcr,
            ScriptExtractorRouter.Resolve(new IntakeExtractionSettings { IronOcr = new IronOcrSettings { LicenseKey = "key" } }));

        Assert.Equal(IntakeExtractionProvider.AzureDocumentIntelligence, ScriptExtractorRouter.Resolve(new IntakeExtractionSettings
        {
            AzureDocumentIntelligence = new AzureDocumentIntelligenceSettings { Enabled = true, Endpoint = "https://example.invalid/", Key = "key" }
        }));

        Assert.Equal(IntakeExtractionProvider.Fake, ScriptExtractorRouter.Resolve(new IntakeExtractionSettings { Provider = "fake" }));
        Assert.Throws<InvalidOperationException>(() => ScriptExtractorRouter.Resolve(new IntakeExtractionSettings { Provider = "Tesseract" }));
    }

    private static (BookletDocument Document, Guid[] Students) Booklet()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var students = new[] { Guid.CreateVersion7(), Guid.CreateVersion7() };
        var essay = new BookletQuestion("1", "Explain recursion.", 10, "Essay", [], 20, []);
        var choice = new BookletQuestion("2", "Pick one.", 2, "Mcq", ["A. Stack", "B. Queue"], 0, []);
        var document = new BookletDocument(Guid.CreateVersion7(), 1, "0194f700", "CSC 301", "Algorithms", "2026/27 S1", "A", "CAT 1", "Cat", 60,
            "01 Dec 2026", "Answer all questions.", 12,
            [new BookletSection("Section A", null, null, 2, [essay, choice])],
            [new BookletStudent(students[0], "CSC/1", "Jane"), new BookletStudent(students[1], "CSC/2", "John")]);

        return (document, students);
    }
}

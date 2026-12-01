using System.Text;
using System.Text.RegularExpressions;
using LE.Application.Features.Assessment.Booklets.Contracts;
using LE.Infrastructure.Features.Assessment.Booklets;
using Microsoft.Extensions.Options;
using QuestPDF.Infrastructure;

namespace LE.Tests.Unit.Features.Assessment;

[Collection(LE.Tests.Unit.TestFixtures.NativePdfCollection.Name)]
public sealed partial class BookletTests
{
    private const string Key = "unit-test-booklet-signing-key-0123456789";

    [Fact]
    public void SignedPayloadsVerifyAndTamperingIsRejected()
    {
        var signer = Signer(Key);
        var payload = new BookletQrPayload("0194f700", Guid.CreateVersion7(), 2, Guid.CreateVersion7(), 3);
        var text = signer.Sign(payload);

        Assert.StartsWith("LE1|0194f700|", text, StringComparison.Ordinal);
        Assert.Equal(payload, signer.Verify(text));
        Assert.Null(signer.Verify(text.Replace("|3|", "|4|", StringComparison.Ordinal)));
        Assert.Null(Signer("another-booklet-signing-key-0123456789").Verify(text));
        Assert.Null(signer.Verify("not a booklet"));
    }

    [Fact]
    public void ShortOrMissingKeysAreNotConfigured()
    {
        Assert.False(Signer(string.Empty).IsConfigured);
        Assert.False(Signer("short").IsConfigured);
        Assert.Throws<InvalidOperationException>(() => Signer("short").Sign(new BookletQrPayload("t", Guid.Empty, 1, Guid.Empty, 1)));
    }

    [Fact]
    public void RosterBookletsRenderACoverAndAnswerPagesPerStudent()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var renderer = new QuestPdfBookletRenderer(Signer(Key));
        var question = new BookletQuestion("1", "Explain recursion.", 10, "Essay", [], 20, []);
        var choice = new BookletQuestion("2", "Pick one.", 2, "Mcq", ["A. Stack", "B. Queue"], 0, []);
        var document = new BookletDocument(Guid.CreateVersion7(), 1, "0194f700", "CSC 301", "Algorithms", "2026/27 S1", "A", "CAT 1", "Cat", 60,
            "01 Dec 2026", "Answer all questions.", 12,
            [new BookletSection("Section A", null, null, 2, [question, choice])],
            [new BookletStudent(Guid.CreateVersion7(), "CSC/1", "Jane"), new BookletStudent(Guid.CreateVersion7(), "CSC/2", "John")]);

        var pdf = renderer.Render(document);

        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 4), StringComparison.Ordinal);
        var pages = PageObject().Matches(Encoding.Latin1.GetString(pdf)).Count;
        Assert.True(pages >= 4, $"Expected at least a cover and an answer page per student, found {pages}.");
        Assert.Equal(0, pages % 2);
    }

    private static HmacBookletQrSigner Signer(string key)
    {
        return new HmacBookletQrSigner(Options.Create(new AssessmentBookletSettings { QrSigningKey = key }));
    }

    [GeneratedRegex(@"/Type\s*/Page[^s]")]
    private static partial Regex PageObject();
}

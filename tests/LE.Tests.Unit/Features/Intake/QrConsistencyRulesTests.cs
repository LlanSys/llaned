using LE.Application.Features.Assessment.Booklets.Contracts;
using LE.Application.Features.Intake.Matching;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.Infrastructure.Features.Assessment.Booklets;
using Microsoft.Extensions.Options;

namespace LE.Tests.Unit.Features.Intake;

public sealed class QrConsistencyRulesTests
{
    private const string Tenant = "0194f700";
    private static readonly HmacBookletQrSigner Signer = new(Options.Create(new AssessmentBookletSettings
    {
        QrSigningKey = "unit-test-booklet-signing-key-0123456789"
    }));

    private readonly Guid _exam = Guid.CreateVersion7();
    private readonly Guid _student = Guid.CreateVersion7();

    [Fact]
    public void ConsistentPagesMatchTheirStudent()
    {
        var result = Evaluate([Page(1), Page(2), Page(3)]);

        Assert.True(result.IsMatch);
        Assert.Equal(_student, result.StudentId);
        Assert.All(result.Pages, page => Assert.True(page.QrPayloadVerified));
    }

    [Fact]
    public void NoReadableCodeIsUnreadable()
    {
        Assert.Equal(IntakeExceptionKind.UnreadableQr, Evaluate([new QrPageRead(1, null), new QrPageRead(2, null)]).Problem);
        Assert.Equal(IntakeExceptionKind.UnreadableQr, Evaluate([]).Problem);
    }

    [Fact]
    public void MixedStudentsAreAMismatch()
    {
        var other = Text(_exam, Guid.CreateVersion7(), 2);
        Assert.Equal(IntakeExceptionKind.QrMismatch, Evaluate([Page(1), new QrPageRead(2, other)]).Problem);
    }

    [Fact]
    public void AnotherExamOrWorkspaceIsAMismatch()
    {
        Assert.Equal(IntakeExceptionKind.QrMismatch, Evaluate([new QrPageRead(1, Text(Guid.CreateVersion7(), _student, 1))]).Problem);
        var foreign = Signer.Sign(new BookletQrPayload("ffffffff", _exam, 1, _student, 1));
        Assert.Equal(IntakeExceptionKind.QrMismatch, Evaluate([new QrPageRead(1, foreign)]).Problem);
    }

    [Fact]
    public void GapsRepeatsAndMissingCodesAreAMismatch()
    {
        Assert.Equal(IntakeExceptionKind.QrMismatch, Evaluate([Page(1), new QrPageRead(2, Text(_exam, _student, 3))]).Problem);
        Assert.Equal(IntakeExceptionKind.QrMismatch, Evaluate([Page(1), new QrPageRead(2, Text(_exam, _student, 1))]).Problem);
        Assert.Equal(IntakeExceptionKind.QrMismatch, Evaluate([Page(1), new QrPageRead(2, null), Page(3)]).Problem);
    }

    [Fact]
    public void ForgedSignaturesAreAMismatch()
    {
        var forged = Text(_exam, _student, 2)[..^3] + "abc";
        var result = Evaluate([Page(1), new QrPageRead(2, forged)]);

        Assert.Equal(IntakeExceptionKind.QrMismatch, result.Problem);
        Assert.False(result.Pages[1].QrPayloadVerified);
    }

    [Fact]
    public void BookletsFromANewerSchemeThanTheBatchAreAMismatch()
    {
        var newer = Signer.Sign(new BookletQrPayload(Tenant, _exam, 3, _student, 1));
        Assert.Equal(IntakeExceptionKind.QrMismatch, Evaluate([new QrPageRead(1, newer)]).Problem);
    }

    private QrMatchResult Evaluate(IReadOnlyList<QrPageRead> pages)
    {
        return QrConsistencyRules.Evaluate(Signer, pages, Tenant, _exam, 2);
    }

    private QrPageRead Page(int page)
    {
        return new QrPageRead(page, Text(_exam, _student, page));
    }

    private static string Text(Guid exam, Guid student, int page)
    {
        return Signer.Sign(new BookletQrPayload(Tenant, exam, 1, student, page));
    }
}

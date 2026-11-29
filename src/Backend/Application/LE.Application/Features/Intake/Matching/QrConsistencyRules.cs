using LE.Application.Features.Assessment.Booklets.Contracts;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Features.Intake.Scripts.Enums;

namespace LE.Application.Features.Intake.Matching;

/// <summary>
/// Booklet QR rules for one script. Every page must carry a QR whose signature verifies; all pages must name this
/// workspace, this exam, one scheme version no newer than the batch's, and one student; and the printed page numbers
/// must run 1..n in scan order with no gaps or repeats. No readable QR at all is UnreadableQr; anything else that
/// breaks the rules is QrMismatch. Verification goes through the Assessment signer contract, a pure function.
/// </summary>
public static class QrConsistencyRules
{
    public static QrMatchResult Evaluate(
        IBookletQrSigner signer,
        IReadOnlyList<QrPageRead> pages,
        string tenantShort,
        Guid examId,
        int schemeVersion)
    {
        ArgumentNullException.ThrowIfNull(signer);
        ArgumentNullException.ThrowIfNull(pages);

        var ordered = pages.OrderBy(page => page.PageNumber).ToList();
        var verified = ordered.Select(page => (page.PageNumber, page.Text, Payload: page.Text is null ? null : signer.Verify(page.Text))).ToList();
        var readings = verified.Select(page => new PageReading(page.PageNumber, page.Payload is not null, page.Payload?.StudentId, page.Payload?.Page, null))
            .ToList();

        if (ordered.Count == 0 || verified.All(page => page.Text is null))
        {
            return Problem(IntakeExceptionKind.UnreadableQr, "No booklet QR code could be read on any page.", readings);
        }

        var forged = verified.Where(page => page.Text is not null && page.Payload is null).Select(page => page.PageNumber).ToList();

        if (forged.Count > 0)
        {
            return Problem(IntakeExceptionKind.QrMismatch, $"The QR code on page {Pages(forged)} is not a valid LlanEd booklet code.", readings);
        }

        var missing = verified.Where(page => page.Payload is null).Select(page => page.PageNumber).ToList();

        if (missing.Count > 0)
        {
            return Problem(IntakeExceptionKind.QrMismatch, $"No QR code could be read on page {Pages(missing)}.", readings);
        }

        var payloads = verified.Select(page => (page.PageNumber, Payload: page.Payload!)).ToList();

        if (payloads.Any(page => !string.Equals(page.Payload.TenantShort, tenantShort, StringComparison.OrdinalIgnoreCase)))
        {
            return Problem(IntakeExceptionKind.QrMismatch, "The booklet belongs to a different workspace.", readings);
        }

        if (payloads.Any(page => page.Payload.ExamId != examId))
        {
            return Problem(IntakeExceptionKind.QrMismatch, "The booklet was printed for a different exam.", readings);
        }

        var versions = payloads.Select(page => page.Payload.SchemeVersion).Distinct().ToList();

        if (versions.Count > 1 || versions[0] < 1 || versions[0] > schemeVersion)
        {
            return Problem(IntakeExceptionKind.QrMismatch, "The pages carry inconsistent marking scheme versions.", readings);
        }

        var students = payloads.Select(page => page.Payload.StudentId).Distinct().ToList();

        if (students.Count > 1)
        {
            return Problem(IntakeExceptionKind.QrMismatch, "The pages belong to different students.", readings);
        }

        for (var index = 0; index < payloads.Count; index++)
        {
            if (payloads[index].Payload.Page != index + 1)
            {
                return Problem(IntakeExceptionKind.QrMismatch,
                    $"Page {payloads[index].PageNumber} is booklet page {payloads[index].Payload.Page}; pages must run 1 to {payloads.Count} in order.",
                    readings);
            }
        }

        return new QrMatchResult(students[0], null, string.Empty, readings);
    }

    private static QrMatchResult Problem(IntakeExceptionKind kind, string detail, IReadOnlyList<PageReading> readings)
    {
        return new QrMatchResult(null, kind, detail, readings);
    }

    private static string Pages(List<int> pages)
    {
        return pages.Count <= 5 ? string.Join(", ", pages) : string.Join(", ", pages.Take(5)) + " and others";
    }
}

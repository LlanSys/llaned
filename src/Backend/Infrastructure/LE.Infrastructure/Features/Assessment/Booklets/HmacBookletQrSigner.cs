using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using LE.Application.Features.Assessment.Booklets.Contracts;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Assessment.Booklets;

/// <summary>
/// Booklet QR text: <c>LE1|tenantShort|examId|schemeVersion|studentId|page|signature</c>. Identifiers are 32-digit
/// hex; the signature is the first 22 characters of base64url HMAC-SHA256 over everything before it.
/// </summary>
public sealed class HmacBookletQrSigner(IOptions<AssessmentBookletSettings> settings) : IBookletQrSigner
{
    private const string Prefix = "LE1";
    private const int SignatureLength = 22;
    private readonly byte[] _key = Encoding.UTF8.GetBytes(settings.Value.QrSigningKey ?? string.Empty);

    public bool IsConfigured => _key.Length >= AssessmentBookletSettings.MinimumKeyLength;

    public string Sign(BookletQrPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        if (!IsConfigured)
        {
            throw new InvalidOperationException("The booklet QR signing key is not configured.");
        }

        var body = string.Join('|', Prefix, payload.TenantShort, payload.ExamId.ToString("N"),
            payload.SchemeVersion.ToString(CultureInfo.InvariantCulture), payload.StudentId.ToString("N"), payload.Page.ToString(CultureInfo.InvariantCulture));
        return body + "|" + Signature(body);
    }

    public BookletQrPayload? Verify(string text)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var parts = text.Split('|');

        if (parts.Length != 7 || parts[0] != Prefix)
        {
            return null;
        }

        var body = text[..text.LastIndexOf('|')];
        var expected = Encoding.ASCII.GetBytes(Signature(body));
        var actual = Encoding.ASCII.GetBytes(parts[6]);

        if (!CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            return null;
        }

        return Guid.TryParseExact(parts[2], "N", out var examId)
            && int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var version)
            && Guid.TryParseExact(parts[4], "N", out var studentId)
            && int.TryParse(parts[5], NumberStyles.None, CultureInfo.InvariantCulture, out var page)
            ? new BookletQrPayload(parts[1], examId, version, studentId, page)
            : null;
    }

    private string Signature(string body)
    {
        var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(body));
        return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_')[..SignatureLength];
    }
}

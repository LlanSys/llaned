namespace LE.Application.Features.Assessment.Booklets.Contracts;

/// <summary>Signs and verifies booklet QR payloads so forged or altered booklets can be detected at intake.</summary>
public interface IBookletQrSigner
{
    /// <summary>False when no signing key is configured.</summary>
    bool IsConfigured { get; }

    string Sign(BookletQrPayload payload);

    /// <summary>Returns the payload when the text is well formed and its signature matches; otherwise null.</summary>
    BookletQrPayload? Verify(string text);
}

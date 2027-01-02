using System.Security.Cryptography;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>The PDF exactly as the client received it, saved with the invoice number in one transaction. It never changes.</summary>
public sealed class InvoiceFile
{
    private InvoiceFile()
    {
    }

    public Guid InvoiceId
    {
        get; private set;
    }

    public byte[] Content { get; private set; } = [];

    /// <summary>SHA-256 in lowercase hexadecimal.</summary>
    public string Checksum { get; private set; } = string.Empty;

    public bool IsIntact => string.Equals(Checksum, Sum(Content), StringComparison.Ordinal);

    public static InvoiceFile Create(Guid invoiceId, byte[] content)
    {
        return new InvoiceFile { InvoiceId = invoiceId, Content = content, Checksum = Sum(content) };
    }

    internal static string Sum(byte[] content)
    {
        return Convert.ToHexStringLower(SHA256.HashData(content));
    }
}

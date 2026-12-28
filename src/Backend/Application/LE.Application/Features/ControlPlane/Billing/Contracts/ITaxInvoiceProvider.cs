using LE.SharedKernel.Dtos.Common;

namespace LE.Application.Features.ControlPlane.Billing.Contracts;

/// <summary>Registers an invoice or credit note with the tax authority before it is issued.</summary>
public interface ITaxInvoiceProvider
{
    /// <summary>True when staff must raise it elsewhere and enter the reference. Such invoices are never issued automatically.</summary>
    bool NeedsReference
    {
        get;
    }

    /// <summary>False prints on the document that it is a test and not a tax invoice.</summary>
    bool IsReal
    {
        get;
    }

    /// <summary>The reference to print, or a failure that stops the document being issued.</summary>
    Task<AppResponse<string>> RegisterAsync(string? enteredReference, CancellationToken cancellationToken);
}

using LE.Application.Features.ControlPlane.Billing.Contracts;
using LE.SharedKernel.Dtos.Common;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Invoices;

/// <summary>Staff raise the document in eTIMS or the accounting system and enter its reference here.</summary>
internal sealed class ManualTaxInvoiceProvider : ITaxInvoiceProvider
{
    public bool NeedsReference => true;

    public bool IsReal => true;

    public Task<AppResponse<string>> RegisterAsync(string? enteredReference, CancellationToken cancellationToken)
    {
        return Task.FromResult(string.IsNullOrWhiteSpace(enteredReference)
            ? AppResponses.Failure<string>("Enter the reference from eTIMS or the accounting system.")
            : AppResponses.Success(enteredReference.Trim()));
    }
}

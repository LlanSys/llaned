using LE.Application.Features.ControlPlane.Billing.Contracts;
using LE.SharedKernel.Dtos.Common;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Invoices;

/// <summary>Registers nothing. Startup refuses it outside Development, and the document says it is a test.</summary>
internal sealed class NoTaxInvoiceProvider : ITaxInvoiceProvider
{
    public bool NeedsReference => false;

    public bool IsReal => false;

    public Task<AppResponse<string>> RegisterAsync(string? enteredReference, CancellationToken cancellationToken)
    {
        return Task.FromResult(AppResponses.Success(enteredReference?.Trim() ?? string.Empty));
    }
}

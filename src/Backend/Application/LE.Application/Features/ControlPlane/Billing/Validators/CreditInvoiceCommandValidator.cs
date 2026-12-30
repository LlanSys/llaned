using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class CreditInvoiceCommandValidator : AbstractValidator<CreditInvoiceCommand>
{
    public CreditInvoiceCommandValidator()
    {
        RuleFor(command => command.Request.Reason).BillingReason();
        RuleFor(command => command.Request.TaxReference).MaximumLength(100);
    }
}

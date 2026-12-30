using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class DiscardInvoiceCommandValidator : AbstractValidator<DiscardInvoiceCommand>
{
    public DiscardInvoiceCommandValidator()
    {
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

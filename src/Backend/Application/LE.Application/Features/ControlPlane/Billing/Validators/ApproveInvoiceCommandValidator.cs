using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class ApproveInvoiceCommandValidator : AbstractValidator<ApproveInvoiceCommand>
{
    public ApproveInvoiceCommandValidator()
    {
        RuleFor(command => command.Request.Version).NotEmpty().MaximumLength(100);
    }
}

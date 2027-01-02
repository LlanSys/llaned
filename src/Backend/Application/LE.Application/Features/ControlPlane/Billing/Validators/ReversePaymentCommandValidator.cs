using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class ReversePaymentCommandValidator : AbstractValidator<ReversePaymentCommand>
{
    public ReversePaymentCommandValidator()
    {
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

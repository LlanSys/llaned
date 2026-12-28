using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class RemoveBillingTermCommandValidator : AbstractValidator<RemoveBillingTermCommand>
{
    public RemoveBillingTermCommandValidator()
    {
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

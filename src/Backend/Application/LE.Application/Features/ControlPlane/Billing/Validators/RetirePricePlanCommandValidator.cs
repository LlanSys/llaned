using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class RetirePricePlanCommandValidator : AbstractValidator<RetirePricePlanCommand>
{
    public RetirePricePlanCommandValidator()
    {
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class SaveBillingTermCommandValidator : AbstractValidator<SaveBillingTermCommand>
{
    public SaveBillingTermCommandValidator()
    {
        RuleFor(command => command.Request.StartsOn).BillingDay();
        RuleFor(command => command.Request.EndsOn).BillingDay().GreaterThan(command => command.Request.StartsOn).WithMessage("The term must end after it starts.");
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

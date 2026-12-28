using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class AssignAccountPlanCommandValidator : AbstractValidator<AssignAccountPlanCommand>
{
    public AssignAccountPlanCommandValidator()
    {
        RuleFor(command => command.Request.PlanId).NotEmpty().WithMessage("Choose a price plan.");
        RuleFor(command => command.Request.StartsOn).BillingDay();
        RuleFor(command => command.Request.DiscountPercent).InclusiveBetween(0m, 100m).PrecisionScale(7, 4, true);
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

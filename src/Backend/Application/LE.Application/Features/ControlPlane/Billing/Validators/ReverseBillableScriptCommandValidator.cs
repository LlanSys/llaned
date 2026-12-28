using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class ReverseBillableScriptCommandValidator : AbstractValidator<ReverseBillableScriptCommand>
{
    public ReverseBillableScriptCommandValidator()
    {
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

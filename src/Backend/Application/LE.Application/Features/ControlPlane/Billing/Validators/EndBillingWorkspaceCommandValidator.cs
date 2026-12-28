using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class EndBillingWorkspaceCommandValidator : AbstractValidator<EndBillingWorkspaceCommand>
{
    public EndBillingWorkspaceCommandValidator()
    {
        RuleFor(command => command.Request.EndsOn).BillingDay();
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

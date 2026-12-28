using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class RemoveBillingWorkspaceCommandValidator : AbstractValidator<RemoveBillingWorkspaceCommand>
{
    public RemoveBillingWorkspaceCommandValidator()
    {
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class LinkBillingWorkspaceCommandValidator : AbstractValidator<LinkBillingWorkspaceCommand>
{
    public LinkBillingWorkspaceCommandValidator()
    {
        RuleFor(command => command.Request.TenantId).NotEmpty().WithMessage("Choose a workspace.");
        RuleFor(command => command.Request.StartsOn).BillingDay();
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

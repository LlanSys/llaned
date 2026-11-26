using FluentValidation;
using LE.Application.Features.ControlPlane.Tenants.Commands;

namespace LE.Application.Features.ControlPlane.Tenants.Validators;

public sealed class ApproveTenantCommandValidator : AbstractValidator<ApproveTenantCommand>
{
    public ApproveTenantCommandValidator()
    {
        RuleFor(command => command.TenantId).NotEmpty();
        RuleFor(command => command.EvidenceReference)
            .NotEmpty()
            .MaximumLength(256)
            .When(command => !command.Retry);
    }
}

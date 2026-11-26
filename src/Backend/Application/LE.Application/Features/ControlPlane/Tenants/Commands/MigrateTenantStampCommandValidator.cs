using FluentValidation;

namespace LE.Application.Features.ControlPlane.Tenants.Commands;

public class MigrateTenantStampCommandValidator : AbstractValidator<MigrateTenantStampCommand>
{
    public MigrateTenantStampCommandValidator()
    {
        RuleFor(x => x.TenantId).NotEmpty();
        RuleFor(x => x.NewDeploymentStampId).NotEmpty();
        RuleFor(x => x.NewDatabaseConnectionString).NotEmpty().MaximumLength(4096);
        RuleFor(x => x.NewClientOrigin)
            .Must(origin => WorkspaceClientOrigin.TryNormalize(origin, out _))
            .WithMessage("The destination client origin is invalid.");
    }
}

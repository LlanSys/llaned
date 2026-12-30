using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class UseCreditCommandValidator : AbstractValidator<UseCreditCommand>
{
    public UseCreditCommandValidator()
    {
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

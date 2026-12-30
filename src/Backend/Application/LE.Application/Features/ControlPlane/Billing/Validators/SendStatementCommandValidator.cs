using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class SendStatementCommandValidator : AbstractValidator<SendStatementCommand>
{
    public SendStatementCommandValidator()
    {
        RuleFor(command => command.Request.StartsOn).BillingDay();
        RuleFor(command => command.Request.EndsOn).BillingDay();
    }
}

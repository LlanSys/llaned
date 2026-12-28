using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class PublishPricePlanVersionCommandValidator : AbstractValidator<PublishPricePlanVersionCommand>
{
    public PublishPricePlanVersionCommandValidator()
    {
        RuleFor(command => command.Request.Amounts).NotNull().SetValidator(new PricePlanAmountsValidator());
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

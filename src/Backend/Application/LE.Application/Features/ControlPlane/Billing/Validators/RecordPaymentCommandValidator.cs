using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.SharedKernel.Features.ControlPlane.Billing;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class RecordPaymentCommandValidator : AbstractValidator<RecordPaymentCommand>
{
    public RecordPaymentCommandValidator()
    {
        RuleFor(command => command.Request.AccountId).NotEmpty();
        RuleFor(command => command.Request.Method).Must(method => BillingChoices.PaymentMethods.Contains(method, StringComparer.Ordinal)).WithMessage("Choose a payment method from the list.");
        RuleFor(command => command.Request.Reference).NotEmpty().WithMessage("Enter the reference.").MaximumLength(100);
        RuleFor(command => command.Request.Amount).BillingAmount();
        RuleFor(command => command.Request.ReceivedOn).BillingDay();
        RuleFor(command => command.Request.Invoices).NotNull();
        RuleForEach(command => command.Request.Invoices).ChildRules(row => row.RuleFor(item => item.Amount).BillingAmount());
    }
}

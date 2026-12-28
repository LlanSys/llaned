using FluentValidation;
using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.SharedKernel.Features.ControlPlane.Billing;

namespace LE.Application.Features.ControlPlane.Billing.Validators;

public sealed class SaveBillingAccountCommandValidator : AbstractValidator<SaveBillingAccountCommand>
{
    public SaveBillingAccountCommandValidator()
    {
        RuleFor(command => command.Request.LegalName).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Request.TaxPin).MaximumLength(32);
        RuleFor(command => command.Request.BillingEmails).NotEmpty().WithMessage("Enter at least one billing email.")
            .Must(emails => emails is null || emails.Count <= 10).WithMessage("Enter at most ten billing emails.");

        RuleForEach(command => command.Request.BillingEmails).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(command => command.Request.Currency).Must(value => BillingChoices.Currencies.Contains(value, StringComparer.Ordinal)).WithMessage("Choose KES or USD.");
        RuleFor(command => command.Request.PeriodKind).Must(value => BillingChoices.PeriodKinds.Contains(value, StringComparer.Ordinal)).WithMessage("Choose a month, term or year.");
        RuleFor(command => command.Request.PaymentDays).InclusiveBetween(0, 365);
        RuleFor(command => command.Request.Version).NotEmpty().When(command => command.Id is not null);
        RuleFor(command => command.Request.Reason).BillingReason();
    }
}

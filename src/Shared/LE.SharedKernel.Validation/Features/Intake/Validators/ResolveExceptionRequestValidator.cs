using FluentValidation;
using LE.SharedKernel.Features.Intake;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Intake.Validators;

public sealed class ResolveExceptionRequestValidator : Validator<ResolveExceptionRequest>
{
    public ResolveExceptionRequestValidator()
    {
        RuleFor(x => x.Action).Must(action => IntakeOptions.IsOneOf(IntakeOptions.ResolveActions, action)).WithMessage("Choose how to resolve the exception.");
        RuleFor(x => x.StudentId).NotEmpty().When(x => string.Equals(x.Action, "AssignStudent", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Choose a student.");

        RuleFor(x => x.Text).NotNull().When(x => string.Equals(x.Action, "Correct", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Enter the corrected answer.");

        RuleFor(x => x.Text).MaximumLength(8000);
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}

using FluentValidation;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Reporting.Validators;

public sealed class SaveGradeScaleRequestValidator : Validator<SaveGradeScaleRequest>
{
    public SaveGradeScaleRequestValidator()
    {
        RuleFor(x => x.Scope).Must(scope => scope is "Level" or "Programme").WithMessage("Choose what the grade scale applies to.");
        RuleFor(x => x.TargetKey).NotEmpty().WithMessage("Choose a programme.").MaximumLength(64);
        RuleFor(x => x.Bands).NotEmpty().WithMessage("Add at least two grades.");
    }
}

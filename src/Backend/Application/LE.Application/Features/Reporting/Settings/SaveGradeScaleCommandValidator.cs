using FluentValidation;
using LE.SharedKernel.Validation.Features.Reporting.Validators;

namespace LE.Application.Features.Reporting.Settings;

public sealed class SaveGradeScaleCommandValidator : AbstractValidator<SaveGradeScaleCommand>
{
    public SaveGradeScaleCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveGradeScaleRequestValidator());
    }
}

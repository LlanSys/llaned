using FluentValidation;
using LE.SharedKernel.Validation.Features.Reporting.Validators;

namespace LE.Application.Features.Reporting.Settings;

public sealed class SaveWeightingCommandValidator : AbstractValidator<SaveWeightingCommand>
{
    public SaveWeightingCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveWeightingRequestValidator());
    }
}

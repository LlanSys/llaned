using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.SecondMarkings;

public sealed class SaveSecondMarkCommandValidator : AbstractValidator<SaveSecondMarkCommand>
{
    public SaveSecondMarkCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveSecondMarkRequestValidator());
    }
}

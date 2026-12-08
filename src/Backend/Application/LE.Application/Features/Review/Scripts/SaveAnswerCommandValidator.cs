using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Scripts;

public sealed class SaveAnswerCommandValidator : AbstractValidator<SaveAnswerCommand>
{
    public SaveAnswerCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveAnswerRequestValidator());
    }
}

using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Scripts;

public sealed class UseNewGradeCommandValidator : AbstractValidator<UseNewGradeCommand>
{
    public UseNewGradeCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ReviewChangeRequestValidator());
    }
}

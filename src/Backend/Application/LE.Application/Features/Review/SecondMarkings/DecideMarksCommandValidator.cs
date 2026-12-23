using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.SecondMarkings;

public sealed class DecideMarksCommandValidator : AbstractValidator<DecideMarksCommand>
{
    public DecideMarksCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new SettleMarksRequestValidator());
    }
}

using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.SecondMarkings;

public sealed class ProposeMarksCommandValidator : AbstractValidator<ProposeMarksCommand>
{
    public ProposeMarksCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new SettleMarksRequestValidator());
    }
}

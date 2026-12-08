using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Moderation;

public sealed class AddToSampleCommandValidator : AbstractValidator<AddToSampleCommand>
{
    public AddToSampleCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new AddToSampleRequestValidator());
    }
}

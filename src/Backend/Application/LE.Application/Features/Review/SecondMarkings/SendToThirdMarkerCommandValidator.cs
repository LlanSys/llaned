using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.SecondMarkings;

public sealed class SendToThirdMarkerCommandValidator : AbstractValidator<SendToThirdMarkerCommand>
{
    public SendToThirdMarkerCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ReviewCommentRequestValidator());
    }
}

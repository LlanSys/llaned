using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Moderation;

public sealed class RecordVerdictCommandValidator : AbstractValidator<RecordVerdictCommand>
{
    public RecordVerdictCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new RecordVerdictRequestValidator());
    }
}

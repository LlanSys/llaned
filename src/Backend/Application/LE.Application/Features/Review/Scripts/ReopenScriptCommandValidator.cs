using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Scripts;

public sealed class ReopenScriptCommandValidator : AbstractValidator<ReopenScriptCommand>
{
    public ReopenScriptCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ReviewChangeRequestValidator());
    }
}

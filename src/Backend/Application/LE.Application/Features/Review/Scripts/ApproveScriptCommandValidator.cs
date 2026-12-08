using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Scripts;

public sealed class ApproveScriptCommandValidator : AbstractValidator<ApproveScriptCommand>
{
    public ApproveScriptCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ReviewChangeRequestValidator());
    }
}

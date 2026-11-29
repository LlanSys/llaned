using FluentValidation;
using LE.SharedKernel.Validation.Features.Intake.Validators;

namespace LE.Application.Features.Intake.Exceptions;

public sealed class ResolveExceptionCommandValidator : AbstractValidator<ResolveExceptionCommand>
{
    public ResolveExceptionCommandValidator()
    {
        RuleFor(x => x.Actor.UserId).NotEmpty();
        RuleFor(x => x.ExceptionId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new ResolveExceptionRequestValidator());
    }
}

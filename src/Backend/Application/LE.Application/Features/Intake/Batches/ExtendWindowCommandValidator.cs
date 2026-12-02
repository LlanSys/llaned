using FluentValidation;
using LE.SharedKernel.Validation.Features.Intake.Validators;

namespace LE.Application.Features.Intake.Batches;

public sealed class ExtendWindowCommandValidator : AbstractValidator<ExtendWindowCommand>
{
    public ExtendWindowCommandValidator()
    {
        RuleFor(x => x.Actor.UserId).NotEmpty();
        RuleFor(x => x.BatchId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new ExtendWindowRequestValidator());
    }
}

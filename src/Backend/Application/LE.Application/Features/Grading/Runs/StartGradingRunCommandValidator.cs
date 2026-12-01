using FluentValidation;
using LE.SharedKernel.Validation.Features.Grading.Validators;

namespace LE.Application.Features.Grading.Runs;

public sealed class StartGradingRunCommandValidator : AbstractValidator<StartGradingRunCommand>
{
    public StartGradingRunCommandValidator()
    {
        RuleFor(x => x.Actor.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new StartGradingRunRequestValidator());
    }
}

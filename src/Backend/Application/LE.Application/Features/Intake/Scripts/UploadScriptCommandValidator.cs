using FluentValidation;

namespace LE.Application.Features.Intake.Scripts;

public sealed class UploadScriptCommandValidator : AbstractValidator<UploadScriptCommand>
{
    public UploadScriptCommandValidator()
    {
        RuleFor(x => x.Actor.UserId).NotEmpty();
        RuleFor(x => x.BatchId).NotEmpty();
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(180).WithMessage("The script file name is invalid.");
        RuleFor(x => x.Length).GreaterThan(0).WithMessage("Choose a nonempty PDF.");
        RuleFor(x => x.RegistrationNumber).MaximumLength(64);
    }
}

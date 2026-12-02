using FluentValidation;

namespace LE.Application.Features.Intake.Students;

public sealed class SubmitStudentScriptCommandValidator : AbstractValidator<SubmitStudentScriptCommand>
{
    public SubmitStudentScriptCommandValidator()
    {
        RuleFor(x => x.Actor.UserId).NotEmpty();
        RuleFor(x => x.Actor.StudentId).NotEmpty();
        RuleFor(x => x.BatchId).NotEmpty();
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(180).WithMessage("The script file name is invalid.");
        RuleFor(x => x.Length).GreaterThan(0).WithMessage("Choose a nonempty PDF.");
    }
}

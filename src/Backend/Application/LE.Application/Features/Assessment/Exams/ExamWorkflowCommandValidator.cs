using FluentValidation;

namespace LE.Application.Features.Assessment.Exams;

public sealed class ExamWorkflowCommandValidator : AbstractValidator<ExamWorkflowCommand>
{
    public ExamWorkflowCommandValidator()
    {
        RuleFor(x => x.ExamId).NotEmpty();
        RuleFor(x => x.Comment).MaximumLength(4000);
        RuleFor(x => x.Comment).NotEmpty().When(x => x.Action == ExamWorkflowAction.RequestChanges)
            .WithMessage("Explain what needs to change.");
    }
}

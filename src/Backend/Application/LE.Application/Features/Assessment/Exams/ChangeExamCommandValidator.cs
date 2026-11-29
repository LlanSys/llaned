using FluentValidation;
using LE.SharedKernel.Validation.Features.Assessment.Validators;

namespace LE.Application.Features.Assessment.Exams;

public sealed class ChangeExamCommandValidator : AbstractValidator<ChangeExamCommand>
{
    public ChangeExamCommandValidator()
    {
        RuleFor(x => x.ExamId).NotEmpty();
        RuleFor(x => x.Details!).SetValidator(new ExamRequestValidator()).When(x => x.Kind == ExamChangeKind.UpdateDetails);
        RuleFor(x => x.Details).NotNull().When(x => x.Kind == ExamChangeKind.UpdateDetails);
        RuleFor(x => x.Section).NotNull().When(x => x.Kind is ExamChangeKind.AddSection or ExamChangeKind.UpdateSection);
        RuleFor(x => x.Section!).SetValidator(new SectionRequestValidator()).When(x => x.Section is not null);
        RuleFor(x => x.Question).NotNull().When(x => x.Kind is ExamChangeKind.AddQuestion or ExamChangeKind.UpdateQuestion);
        RuleFor(x => x.Question!).SetValidator(new QuestionRequestValidator()).When(x => x.Question is not null);
        RuleFor(x => x.Scheme).NotNull().When(x => x.Kind == ExamChangeKind.SaveScheme);
        RuleFor(x => x.TargetId).NotEmpty().When(x => x.Kind is not (ExamChangeKind.UpdateDetails or ExamChangeKind.AddSection or ExamChangeKind.SaveScheme));
    }
}

using FluentValidation;
using LE.SharedKernel.Validation.Features.Assessment.Validators;

namespace LE.Application.Features.Assessment.Exams;

public sealed class CreateExamCommandValidator : AbstractValidator<CreateExamCommand>
{
    public CreateExamCommandValidator()
    {
        RuleFor(x => x.Actor.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new ExamRequestValidator());
        RuleFor(x => x.Request.CourseOfferingId).NotEmpty().WithMessage("Choose a course offering.");
    }
}

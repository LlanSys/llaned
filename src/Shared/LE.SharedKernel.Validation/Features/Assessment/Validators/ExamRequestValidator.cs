using FluentValidation;
using LE.SharedKernel.Features.Assessment;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Assessment.Validators;

public sealed class ExamRequestValidator : Validator<ExamRequest>
{
    public ExamRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("Exam title is required.").MaximumLength(200);
        RuleFor(x => x.Kind).Must(kind => AssessmentOptions.IsOneOf(AssessmentOptions.ExamKinds, kind)).WithMessage("Choose an exam kind.");
        RuleFor(x => x.Instructions).MaximumLength(4000);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(1, 1440).WithMessage("Duration must be between 1 and 1440 minutes.");
    }
}

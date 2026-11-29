using FluentValidation;
using LE.SharedKernel.Features.Assessment;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Assessment.Validators;

public sealed class QuestionRequestValidator : Validator<QuestionRequest>
{
    public QuestionRequestValidator()
    {
        RuleFor(x => x.Number).NotEmpty().WithMessage("Question number is required.").MaximumLength(16);
        RuleFor(x => x.Type).Must(type => AssessmentOptions.IsOneOf(AssessmentOptions.QuestionTypes, type)).WithMessage("Choose a question type.");
        RuleFor(x => x.Stem).NotEmpty().WithMessage("Question text is required.").MaximumLength(8000);
        RuleFor(x => x.MaxMarks).InclusiveBetween(0.01m, 1000m).WithMessage("Marks must be between 0.01 and 1000.");
        RuleFor(x => x.Options).NotNull();
        RuleFor(x => x.Parts).NotNull();
        RuleForEach(x => x.Parts).SetValidator(new PartRequestValidator());
    }
}

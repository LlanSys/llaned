using FluentValidation;
using LE.SharedKernel.Features.Assessment;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Assessment.Validators;

public sealed class PartRequestValidator : Validator<PartRequest>
{
    public PartRequestValidator()
    {
        RuleFor(x => x.Label).NotEmpty().WithMessage("Part label is required.").MaximumLength(8);
        RuleFor(x => x.Type).Must(type => AssessmentOptions.IsOneOf(AssessmentOptions.PartTypes, type)).WithMessage("Choose a part type.");
        RuleFor(x => x.Stem).NotEmpty().WithMessage("Part text is required.").MaximumLength(8000);
        RuleFor(x => x.MaxMarks).InclusiveBetween(0.01m, 1000m).WithMessage("Marks must be between 0.01 and 1000.");
        RuleForEach(x => x.Children).SetValidator(this);
    }
}

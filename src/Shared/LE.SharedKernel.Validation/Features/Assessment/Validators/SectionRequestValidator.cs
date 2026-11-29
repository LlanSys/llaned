using FluentValidation;
using LE.SharedKernel.Features.Assessment.Sections.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Assessment.Validators;

public sealed class SectionRequestValidator : Validator<SectionRequest>
{
    public SectionRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("Section title is required.").MaximumLength(200);
        RuleFor(x => x.Instructions).MaximumLength(2000);
        RuleFor(x => x.RequiredAnswers).GreaterThan(0).When(x => x.RequiredAnswers is not null)
            .WithMessage("\"Answer any\" needs at least one question.");
    }
}

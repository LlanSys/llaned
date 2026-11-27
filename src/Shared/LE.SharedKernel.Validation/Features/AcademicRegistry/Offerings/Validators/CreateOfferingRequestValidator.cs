using FluentValidation;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.AcademicRegistry.Offerings.Validators;

public sealed class CreateOfferingRequestValidator : Validator<CreateOfferingRequest>
{
    public CreateOfferingRequestValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty().WithMessage("Choose a course.");
        RuleFor(x => x.TermId).NotEmpty().WithMessage("Choose a term.");
        RuleFor(x => x.GroupCode).MaximumLength(16).WithMessage("Group cannot exceed 16 characters.");
    }
}

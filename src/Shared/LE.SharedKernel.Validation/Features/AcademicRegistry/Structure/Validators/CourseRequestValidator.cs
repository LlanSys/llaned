using FluentValidation;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Common;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.AcademicRegistry.Structure.Validators;

public sealed class CourseRequestValidator : Validator<CourseRequest>
{
    public CourseRequestValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty().WithMessage("Choose a department.");
        RuleFor(x => x.Code).AcademicCode("Course code");
        RuleFor(x => x.Title).RequiredText("Course title", 200);
        RuleFor(x => x.CreditHours).InclusiveBetween(0, 60).WithMessage("Credit hours must be between 0 and 60.");
    }
}

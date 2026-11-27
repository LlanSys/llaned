using FluentValidation;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Common;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.AcademicRegistry.Structure.Validators;

public sealed class DepartmentRequestValidator : Validator<DepartmentRequest>
{
    public DepartmentRequestValidator()
    {
        RuleFor(x => x.FacultyId).NotEmpty().WithMessage("Choose a faculty.");
        RuleFor(x => x.Code).AcademicCode("Department code");
        RuleFor(x => x.Name).RequiredText("Department name", 200);
        RuleFor(x => x.HeadOfDepartmentUserId).MaximumLength(450).WithMessage("The head of department reference is too long.");
    }
}

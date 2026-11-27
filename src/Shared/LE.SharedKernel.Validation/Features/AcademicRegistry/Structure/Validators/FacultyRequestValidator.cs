using FluentValidation;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Common;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.AcademicRegistry.Structure.Validators;

public sealed class FacultyRequestValidator : Validator<FacultyRequest>
{
    public FacultyRequestValidator()
    {
        RuleFor(x => x.Code).AcademicCode("Faculty code");
        RuleFor(x => x.Name).RequiredText("Faculty name", 200);
    }
}

using FluentValidation;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Structure.Validators;

namespace LE.Application.Features.AcademicRegistry.Departments;

public sealed class UpdateDepartmentCommandValidator : AbstractValidator<UpdateDepartmentCommand>
{
    public UpdateDepartmentCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new DepartmentRequestValidator());
    }
}

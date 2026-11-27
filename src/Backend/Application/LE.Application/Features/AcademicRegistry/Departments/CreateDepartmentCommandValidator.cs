using FluentValidation;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Structure.Validators;

namespace LE.Application.Features.AcademicRegistry.Departments;

public sealed class CreateDepartmentCommandValidator : AbstractValidator<CreateDepartmentCommand>
{
    public CreateDepartmentCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new DepartmentRequestValidator());
    }
}

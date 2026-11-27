using FluentValidation;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.AcademicRegistry.Offerings.Validators;

public sealed class AssignLecturerRequestValidator : Validator<AssignLecturerRequest>
{
    public AssignLecturerRequestValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage("Enter the lecturer's user ID.")
            .MaximumLength(450).WithMessage("The user reference is too long.");

        RuleFor(x => x.Role).Must(role => AcademicOptions.IsOneOf(AcademicOptions.LecturerRoles, role))
            .WithMessage("Choose a supported lecturer role.");
    }
}

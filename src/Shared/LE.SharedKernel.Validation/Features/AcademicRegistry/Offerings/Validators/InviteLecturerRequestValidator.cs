using FluentValidation;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.AcademicRegistry.Offerings.Validators;

public sealed class InviteLecturerRequestValidator : Validator<InviteLecturerRequest>
{
    public InviteLecturerRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().WithMessage("Enter the lecturer's first name.")
            .MaximumLength(50).WithMessage("The first name is too long.");

        RuleFor(x => x.LastName).NotEmpty().WithMessage("Enter the lecturer's last name.")
            .MaximumLength(50).WithMessage("The last name is too long.");

        RuleFor(x => x.Email).NotEmpty().WithMessage("Enter the lecturer's email.")
            .EmailAddress().WithMessage("Enter a valid email address.")
            .MaximumLength(256).WithMessage("The email is too long.");

        RuleFor(x => x.Role).Must(role => AcademicOptions.IsOneOf(AcademicOptions.LecturerRoles, role))
            .WithMessage("Choose a supported lecturer role.");
    }
}

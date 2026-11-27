using FluentValidation;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Common;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.AcademicRegistry.Rosters.Validators;

public sealed class EnrollStudentRequestValidator : Validator<EnrollStudentRequest>
{
    public EnrollStudentRequestValidator()
    {
        RuleFor(x => x.RegistrationNumber).RequiredText("Registration number", 40);
        RuleFor(x => x.FullName).RequiredText("Full name", 200);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Enter a valid email address.").MaximumLength(256);

        RuleFor(x => x.ProgrammeCode).MaximumLength(32).WithMessage("Programme code cannot exceed 32 characters.");
    }
}

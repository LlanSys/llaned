using FluentValidation;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Terms.Validators;

namespace LE.Application.Features.AcademicRegistry.Terms;

public sealed class CreateTermCommandValidator : AbstractValidator<CreateTermCommand>
{
    public CreateTermCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new TermRequestValidator());
    }
}

using FluentValidation;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Terms.Validators;

namespace LE.Application.Features.AcademicRegistry.Terms;

public sealed class UpdateTermCommandValidator : AbstractValidator<UpdateTermCommand>
{
    public UpdateTermCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new TermRequestValidator());
    }
}

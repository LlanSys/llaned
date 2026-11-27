using FluentValidation;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Offerings.Validators;

namespace LE.Application.Features.AcademicRegistry.Offerings;

public sealed class CreateOfferingCommandValidator : AbstractValidator<CreateOfferingCommand>
{
    public CreateOfferingCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new CreateOfferingRequestValidator());
    }
}

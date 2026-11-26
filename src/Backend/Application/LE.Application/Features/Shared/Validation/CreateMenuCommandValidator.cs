using LE.Application.Features.IAM.Menus.Commands;
using LE.SharedKernel.Validation.Features.IAM.Menus.Validators;
using FluentValidation;

namespace LE.Application.Features.Shared.Validation;

public sealed class CreateMenuCommandValidator : AbstractValidator<CreateMenuCommand>
{
    public CreateMenuCommandValidator()
    {
        RuleFor(x => x.Request).SetValidator(new CreateMenuRequestValidator());
        RuleFor(x => x.UserId).NotEmpty().WithMessage("Current user is required.");
    }
}

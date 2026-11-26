using LE.Application.Features.IAM.Menus.Commands;
using LE.SharedKernel.Validation.Features.IAM.Menus.Validators;
using FluentValidation;

namespace LE.Application.Features.Shared.Validation;

public sealed class UpdateMenuCommandValidator : AbstractValidator<UpdateMenuCommand>
{
    public UpdateMenuCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Menu ID is required.");
        RuleFor(x => x.Request).SetValidator(new UpdateMenuRequestValidator());
        RuleFor(x => x.UserId).NotEmpty().WithMessage("Current user is required.");
    }
}

using LE.SharedKernel.Features.IAM.Menus.Dtos;
using LE.SharedKernel.Validation.Validators.Common;
using FluentValidation;

namespace LE.SharedKernel.Validation.Features.IAM.Menus.Validators;

public sealed class UpdateMenuRequestValidator : Validator<UpdateMenuRequest>
{
    public UpdateMenuRequestValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Menu ID is required.");

        RuleFor(x => new CreateMenuRequest
        {
            ParentId = x.ParentId,

            Title = x.Title,
            Description = x.Description,
            Url = x.Url,
            Icon = x.Icon,
            Placement = x.Placement,
            RequiredRoleNames = x.RequiredRoleNames,
            RequiredPermissionKeys = x.RequiredPermissionKeys,
            RequiredPermissionKey = x.RequiredPermissionKey
        }).SetValidator(new CreateMenuRequestValidator());
    }
}

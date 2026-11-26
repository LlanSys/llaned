using LE.SharedKernel.Features.IAM.Permissions.Dtos;
using LE.SharedKernel.Validation.Validators.Common;
using FluentValidation;

namespace LE.SharedKernel.Validation.Features.IAM.Permissions.Validators;

public sealed class UpdatePermissionRequestValidator : Validator<UpdatePermissionRequest>
{
    public UpdatePermissionRequestValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Permission ID is required.");

        RuleFor(x => new CreatePermissionRequest
        {

            Context = x.Context,
            Resource = x.Resource,
            Action = x.Action,
            Description = x.Description
        }).SetValidator(new CreatePermissionRequestValidator());
    }
}

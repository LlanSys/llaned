using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.SharedKernel.Validation.Validators.Common;
using FluentValidation;

namespace LE.SharedKernel.Validation.Features.IAM.Users.Validators;

public sealed class CreateRoleRequestValidator : Validator<CreateRoleRequest>
{
    public CreateRoleRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(80);
    }
}

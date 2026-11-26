using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.SharedKernel.Validation.Validators.Common;
using FluentValidation;

namespace LE.SharedKernel.Validation.Features.IAM.Users.Validators;

public sealed class ForgotPasswordRequestValidator : Validator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}

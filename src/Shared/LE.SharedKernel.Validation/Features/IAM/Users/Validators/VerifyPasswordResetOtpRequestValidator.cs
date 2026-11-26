using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.SharedKernel.Validation.Validators.Common;
using FluentValidation;

namespace LE.SharedKernel.Validation.Features.IAM.Users.Validators;

public sealed class VerifyPasswordResetOtpRequestValidator : Validator<VerifyPasswordResetOtpRequest>
{
    public VerifyPasswordResetOtpRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(request => request.Code).NotEmpty().Matches("^\\d{6}$");
    }
}

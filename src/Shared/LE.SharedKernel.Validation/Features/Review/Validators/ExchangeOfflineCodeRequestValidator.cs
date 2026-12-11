using FluentValidation;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class ExchangeOfflineCodeRequestValidator : Validator<ExchangeOfflineCodeRequest>
{
    public ExchangeOfflineCodeRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage("The offline link is incomplete.").MaximumLength(128).WithMessage("The offline link is not valid.");
        RuleFor(x => x.DeviceToken).MaximumLength(128).WithMessage("The device token is not valid.");
    }
}

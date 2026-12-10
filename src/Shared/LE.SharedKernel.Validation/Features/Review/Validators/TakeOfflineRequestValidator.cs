using FluentValidation;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class TakeOfflineRequestValidator : Validator<TakeOfflineRequest>
{
    public TakeOfflineRequestValidator()
    {
        RuleFor(x => x.BatchId).NotEmpty().WithMessage("Choose a batch to take offline.");
        RuleFor(x => x.DeviceLabel).MaximumLength(OfflineMarking.DeviceLabelMaxLength)
            .WithMessage($"The device name must be {OfflineMarking.DeviceLabelMaxLength} characters or fewer.");
    }
}

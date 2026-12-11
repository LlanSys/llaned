using FluentValidation;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class OfflineBlockRequestValidator : Validator<OfflineBlockRequest>
{
    public OfflineBlockRequestValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage("Choose the lecturer to block.").MaximumLength(128).WithMessage("Choose the lecturer to block.");
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage("The reason must be 500 characters or fewer.");
    }
}

using FluentValidation;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class RevokeOfflineRequestValidator : Validator<RevokeOfflineRequest>
{
    public RevokeOfflineRequestValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage("The reason must be 500 characters or fewer.");
    }
}

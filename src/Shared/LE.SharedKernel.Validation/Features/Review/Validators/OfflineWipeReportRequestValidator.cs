using FluentValidation;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class OfflineWipeReportRequestValidator : Validator<OfflineWipeReportRequest>
{
    public OfflineWipeReportRequestValidator()
    {
        RuleFor(x => x.WipeKey).NotEmpty().WithMessage("The wipe report is incomplete.").MaximumLength(128).WithMessage("The wipe report is not valid.");
    }
}

using FluentValidation;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Features.Submissions;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Intake.Validators;

public sealed class ExtendWindowRequestValidator : Validator<ExtendWindowRequest>
{
    public ExtendWindowRequestValidator()
    {
        RuleFor(x => x.DueAt).NotEmpty().WithMessage("Enter the new deadline.");
        RuleFor(x => x.GraceMinutes).InclusiveBetween(0, SubmissionsAccess.MaxGraceMinutes)
            .WithMessage($"The grace period must be between 0 and {SubmissionsAccess.MaxGraceMinutes} minutes.");
    }
}

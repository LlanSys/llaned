using FluentValidation;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Grading.Validators;

public sealed class StartGradingRunRequestValidator : Validator<StartGradingRunRequest>
{
    public StartGradingRunRequestValidator()
    {
        RuleFor(x => x.BatchId).NotEmpty().WithMessage("Choose a batch to grade.");
    }
}

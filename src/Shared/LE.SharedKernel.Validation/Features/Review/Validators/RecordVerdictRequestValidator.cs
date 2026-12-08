using FluentValidation;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class RecordVerdictRequestValidator : Validator<RecordVerdictRequest>
{
    public RecordVerdictRequestValidator()
    {
        RuleFor(x => x.ScriptId).NotEmpty().WithMessage("Choose a script.");
        RuleFor(x => x.Verdict).Must(verdict => verdict is "Agree" or "Query").WithMessage("Choose Agree or Query.");
        RuleFor(x => x.Comment).NotEmpty().When(x => x.Verdict == "Query").WithMessage("Say what you are querying.");
        RuleFor(x => x.Comment).MaximumLength(1000).WithMessage("The comment must be 1000 characters or fewer.");
        RuleFor(x => x.RowVersion).NotEmpty().WithMessage("Reload the page and try again.");
    }
}

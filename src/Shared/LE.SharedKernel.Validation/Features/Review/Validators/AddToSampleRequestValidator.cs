using FluentValidation;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class AddToSampleRequestValidator : Validator<AddToSampleRequest>
{
    public AddToSampleRequestValidator()
    {
        RuleFor(x => x.ScriptId).NotEmpty().WithMessage("Choose a script.");
        RuleFor(x => x.RowVersion).NotEmpty().WithMessage("Reload the page and try again.");
    }
}

using FluentValidation;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Assessment.Validators;

public sealed class ReviseSchemeRequestValidator : Validator<ReviseSchemeRequest>
{
    public ReviseSchemeRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Give a reason for the revision.").MaximumLength(1000);
        RuleFor(x => x.Scheme).NotNull();
    }
}

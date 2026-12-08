using FluentValidation;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Reporting.Validators;

public sealed class IssueMarksheetRequestValidator : Validator<IssueMarksheetRequest>
{
    public IssueMarksheetRequestValidator()
    {
        RuleFor(x => x.Fingerprint).NotEmpty().WithMessage("Reload the page and try again.").MaximumLength(64);
    }
}

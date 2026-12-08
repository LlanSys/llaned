using FluentValidation;
using LE.SharedKernel.Validation.Features.Reporting.Validators;

namespace LE.Application.Features.Reporting.Marksheets;

public sealed class IssueMarksheetCommandValidator : AbstractValidator<IssueMarksheetCommand>
{
    public IssueMarksheetCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new IssueMarksheetRequestValidator());
    }
}

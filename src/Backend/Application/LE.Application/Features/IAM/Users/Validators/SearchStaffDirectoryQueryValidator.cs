using FluentValidation;
using LE.Application.Features.IAM.Users.Queries;

namespace LE.Application.Features.IAM.Users.Validators;

public sealed class SearchStaffDirectoryQueryValidator : AbstractValidator<SearchStaffDirectoryQuery>
{
    public SearchStaffDirectoryQueryValidator()
    {
        RuleFor(x => x.Search).MaximumLength(100);
    }
}

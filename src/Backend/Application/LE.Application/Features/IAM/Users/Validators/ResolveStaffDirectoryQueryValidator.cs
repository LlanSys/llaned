using FluentValidation;
using LE.Application.Features.IAM.Users.Queries;
using LE.SharedKernel.Features.IAM.Users.Dtos;

namespace LE.Application.Features.IAM.Users.Validators;

public sealed class ResolveStaffDirectoryQueryValidator : AbstractValidator<ResolveStaffDirectoryQuery>
{
    public ResolveStaffDirectoryQueryValidator()
    {
        RuleFor(x => x.Ids).NotNull()
            .Must(ids => ids is null || ids.Count <= ResolveDirectoryUsersRequest.MaxIds)
            .WithMessage($"Resolve at most {ResolveDirectoryUsersRequest.MaxIds} users at a time.");

        RuleForEach(x => x.Ids).NotEmpty().MaximumLength(450);
    }
}

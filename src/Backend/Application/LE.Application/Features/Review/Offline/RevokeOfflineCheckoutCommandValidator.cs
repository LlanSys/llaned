using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Offline;

public sealed class RevokeOfflineCheckoutCommandValidator : AbstractValidator<RevokeOfflineCheckoutCommand>
{
    public RevokeOfflineCheckoutCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new RevokeOfflineRequestValidator());
    }
}

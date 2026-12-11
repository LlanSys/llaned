using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Offline;

public sealed class TakeBatchOfflineCommandValidator : AbstractValidator<TakeBatchOfflineCommand>
{
    public TakeBatchOfflineCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new TakeOfflineRequestValidator());
    }
}

using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Offline;

public sealed class BlockOfflineMarkingCommandValidator : AbstractValidator<BlockOfflineMarkingCommand>
{
    public BlockOfflineMarkingCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new OfflineBlockRequestValidator());
    }
}

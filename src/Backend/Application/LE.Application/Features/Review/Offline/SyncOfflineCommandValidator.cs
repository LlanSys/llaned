using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Offline;

public sealed class SyncOfflineCommandValidator : AbstractValidator<SyncOfflineCommand>
{
    public SyncOfflineCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new OfflineSyncRequestValidator());
    }
}

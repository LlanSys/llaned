using FluentValidation;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class OfflineSyncRequestValidator : Validator<OfflineSyncRequest>
{
    private const int MaxCheckouts = 100;

    public OfflineSyncRequestValidator()
    {
        RuleFor(x => x.Changes).NotNull().Must(changes => changes.Count <= OfflineMarking.MaxChangesPerSync)
            .WithMessage($"Send at most {OfflineMarking.MaxChangesPerSync} changes at a time.");

        RuleForEach(x => x.Changes).SetValidator(new OfflineChangeRequestValidator());
        RuleFor(x => x.CheckoutIds).NotNull().Must(ids => ids.Count <= MaxCheckouts).WithMessage($"Ask for at most {MaxCheckouts} copies at a time.");
        RuleFor(x => x.WipedCheckoutIds).NotNull().Must(ids => ids.Count <= MaxCheckouts).WithMessage($"Confirm at most {MaxCheckouts} copies at a time.");
    }
}

using FluentValidation;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class OfflineChangeRequestValidator : Validator<OfflineChangeRequest>
{
    public OfflineChangeRequestValidator()
    {
        RuleFor(x => x.CheckoutId).NotEmpty().WithMessage("Each change needs its offline copy.");
        RuleFor(x => x.IdempotencyKey).NotEmpty().WithMessage("Each change needs a key.")
            .MaximumLength(OfflineMarking.KeyMaxLength).WithMessage($"A change key must be {OfflineMarking.KeyMaxLength} characters or fewer.");

        RuleFor(x => x.ScriptId).NotEmpty().WithMessage("Each change needs its script.");
        RuleFor(x => x.ScriptRowVersion).NotEmpty().WithMessage("Each change needs the script version it was made on.")
            .MaximumLength(64).WithMessage("The script version is not valid.");

        RuleFor(x => x.Kind).Must(kind => kind is OfflineMarking.SaveAnswer or OfflineMarking.ApproveScript)
            .WithMessage("A change is SaveAnswer or ApproveScript.");

        RuleFor(x => x.AnswerId).NotEmpty().When(x => x.Kind == OfflineMarking.SaveAnswer).WithMessage("A saved mark needs its answer.");
        RuleFor(x => x.Mark).GreaterThanOrEqualTo(0m).WithMessage("The mark cannot be below 0.");
        RuleFor(x => x.InternalReason).MaximumLength(500).WithMessage("The reason must be 500 characters or fewer.");
        RuleFor(x => x.StudentComment).MaximumLength(1000).WithMessage("The comment must be 1000 characters or fewer.");
    }
}

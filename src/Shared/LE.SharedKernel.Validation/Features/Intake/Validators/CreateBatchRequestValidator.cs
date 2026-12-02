using FluentValidation;
using LE.SharedKernel.Features.Intake;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Features.Submissions;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Intake.Validators;

public sealed class CreateBatchRequestValidator : Validator<CreateBatchRequest>
{
    public CreateBatchRequestValidator()
    {
        RuleFor(x => x.ExamId).NotEmpty().WithMessage("Choose a published exam.");
        RuleFor(x => x.Source).Must(source => IntakeOptions.IsOneOf(IntakeOptions.BatchSources, source)).WithMessage("Choose who uploads the scripts.");
        RuleFor(x => x.PaperKind).Must(kind => IntakeOptions.IsOneOf(IntakeOptions.PaperKinds, kind)).WithMessage("Choose a paper kind.");
        RuleFor(x => x.Venue).MaximumLength(120);

        When(x => !IsWindow(x), () =>
        {
            RuleFor(x => x.SittingDate).NotNull().WithMessage("Enter the sitting date.");
            RuleFor(x => x.ExpectedScriptCount).InclusiveBetween(1, 5000).WithMessage("Expected scripts must be between 1 and 5000.");
        });

        When(IsWindow, () =>
        {
            RuleFor(x => x.OpensAt).NotNull().WithMessage("Enter when uploads open.");
            RuleFor(x => x.DueAt).NotNull().WithMessage("Enter the deadline.");
            RuleFor(x => x).Must(x => x.DueAt > x.OpensAt).When(x => x.OpensAt is not null && x.DueAt is not null)
                .WithMessage("The deadline must be after the opening time.");

            RuleFor(x => x.GraceMinutes).InclusiveBetween(0, SubmissionsAccess.MaxGraceMinutes)
                .WithMessage($"The grace period must be between 0 and {SubmissionsAccess.MaxGraceMinutes} minutes.");
        });
    }

    private static bool IsWindow(CreateBatchRequest request)
    {
        return string.Equals(request.Source, "StudentSubmission", StringComparison.OrdinalIgnoreCase);
    }
}

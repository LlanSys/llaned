using FluentValidation;
using LE.SharedKernel.Features.Intake;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Intake.Validators;

public sealed class CreateBatchRequestValidator : Validator<CreateBatchRequest>
{
    public CreateBatchRequestValidator()
    {
        RuleFor(x => x.ExamId).NotEmpty().WithMessage("Choose a published exam.");
        RuleFor(x => x.PaperKind).Must(kind => IntakeOptions.IsOneOf(IntakeOptions.PaperKinds, kind)).WithMessage("Choose a paper kind.");
        RuleFor(x => x.Venue).MaximumLength(120);
        RuleFor(x => x.SittingDate).NotNull().WithMessage("Enter the sitting date.");
        RuleFor(x => x.ExpectedScriptCount).InclusiveBetween(1, 5000).WithMessage("Expected scripts must be between 1 and 5000.");
    }
}

using FluentValidation;
using LE.SharedKernel.Validation.Features.Intake.Validators;

namespace LE.Application.Features.Intake.Batches;

public sealed class CreateBatchCommandValidator : AbstractValidator<CreateBatchCommand>
{
    public CreateBatchCommandValidator()
    {
        RuleFor(x => x.Actor.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new CreateBatchRequestValidator());
    }
}

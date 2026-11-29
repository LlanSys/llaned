using FluentValidation;
using LE.SharedKernel.Validation.Features.Assessment.Validators;

namespace LE.Application.Features.Assessment.Exams;

public sealed class ReviseSchemeCommandValidator : AbstractValidator<ReviseSchemeCommand>
{
    public ReviseSchemeCommandValidator()
    {
        RuleFor(x => x.ExamId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new ReviseSchemeRequestValidator());
    }
}

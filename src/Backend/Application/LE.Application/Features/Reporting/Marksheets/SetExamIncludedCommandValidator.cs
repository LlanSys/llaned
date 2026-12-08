using FluentValidation;

namespace LE.Application.Features.Reporting.Marksheets;

public sealed class SetExamIncludedCommandValidator : AbstractValidator<SetExamIncludedCommand>
{
    public SetExamIncludedCommandValidator()
    {
        RuleFor(x => x.Request).NotNull();
    }
}

using FluentValidation;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class SettleMarksRequestValidator : Validator<SettleMarksRequest>
{
    public SettleMarksRequestValidator()
    {
        RuleFor(x => x.Marks).NotEmpty().WithMessage("Give a mark for every answer.");
        RuleFor(x => x.Marks).Must(marks => marks.All(mark => mark is not null) && marks.Select(mark => mark.AnswerId).Distinct().Count() == marks.Count)
            .When(x => x.Marks is { Count: > 0 }).WithMessage("Give each answer one mark.");

        RuleForEach(x => x.Marks).Must(mark => mark is null || mark.Mark >= 0m).WithMessage("The mark cannot be below 0.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Say why these marks are right.");
        RuleFor(x => x.Reason).MaximumLength(900).WithMessage("The reason must be 900 characters or fewer.");
        RuleFor(x => x.RowVersion).NotEmpty().WithMessage("Reload the page and try again.");
    }
}

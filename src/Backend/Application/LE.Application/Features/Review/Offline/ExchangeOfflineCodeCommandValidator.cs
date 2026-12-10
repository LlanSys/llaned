using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Offline;

public sealed class ExchangeOfflineCodeCommandValidator : AbstractValidator<ExchangeOfflineCodeCommand>
{
    public ExchangeOfflineCodeCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ExchangeOfflineCodeRequestValidator());
    }
}

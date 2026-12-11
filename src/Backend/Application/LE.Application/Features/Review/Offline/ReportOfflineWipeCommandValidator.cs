using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Offline;

public sealed class ReportOfflineWipeCommandValidator : AbstractValidator<ReportOfflineWipeCommand>
{
    public ReportOfflineWipeCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new OfflineWipeReportRequestValidator());
    }
}

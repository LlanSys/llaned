using FluentValidation;
using LE.SharedKernel.Features.AcademicRegistry.Rosters;

namespace LE.Application.Features.AcademicRegistry.Rosters;

public sealed class ImportRosterCommandValidator : AbstractValidator<ImportRosterCommand>
{
    public ImportRosterCommandValidator()
    {
        RuleFor(x => x.OfferingId).NotEmpty();
        RuleFor(x => x.Content).NotNull();
        RuleFor(x => x.ActorId).NotEmpty();
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(260)
            .Must(name => name is not null && name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Upload a .csv file.");

        RuleFor(x => x.Length).GreaterThan(0).WithMessage("The file is empty.")
            .LessThanOrEqualTo(RosterCsvFormat.MaxBytes).WithMessage("The file is larger than 2 MB.");
    }
}

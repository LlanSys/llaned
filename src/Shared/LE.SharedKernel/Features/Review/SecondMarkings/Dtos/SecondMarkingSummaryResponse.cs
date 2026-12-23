namespace LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

/// <summary>
/// One script's second marking as listed in its batch. Status is Open, Differs, WithThirdMarker or Settled; Outcome is
/// None, Averaged, Agreed or ThirdMarker. Totals the user may not see yet are null.
/// </summary>
public sealed record SecondMarkingSummaryResponse(
    Guid ScriptId,
    string? RegistrationNumber,
    string? StudentName,
    string Status,
    string Outcome,
    decimal MaxMarks,
    decimal? FirstTotal,
    decimal? SecondTotal,
    decimal? SettledTotal,
    bool WaitsForYou);

namespace LE.SharedKernel.Features.Reporting.Reports.Dtos;

/// <summary>What a report can be for. Empty when the user may not run reports across courses.</summary>
public sealed record ReportChoicesResponse(bool CanReport, IReadOnlyList<ReportChoiceResponse> Programmes, IReadOnlyList<ReportChoiceResponse> Terms);

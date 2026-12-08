namespace LE.SharedKernel.Features.Reporting.Settings.Dtos;

public sealed record WeightingResponse(Guid Id, string Scope, Guid TargetId, string Label, int CatPercent, string RowVersion);

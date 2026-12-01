namespace LE.SharedKernel.Features.Grading.Runs.Dtos;

/// <summary>Whether the caller may start, cancel, resume or re-grade. The API enforces it either way.</summary>
public sealed record GradingPermissionsResponse(bool CanRun);

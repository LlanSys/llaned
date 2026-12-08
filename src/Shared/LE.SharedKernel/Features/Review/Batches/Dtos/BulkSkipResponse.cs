namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>A script bulk approval left for a person, and why.</summary>
public sealed record BulkSkipResponse(Guid ScriptId, string? RegistrationNumber, string Reason);

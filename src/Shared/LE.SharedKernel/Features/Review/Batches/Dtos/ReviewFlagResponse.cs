namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>A flagged answer the lecturer has not settled yet.</summary>
public sealed record ReviewFlagResponse(Guid ScriptId, Guid AnswerId, string? RegistrationNumber, string? StudentName, string Label, string? Reason);

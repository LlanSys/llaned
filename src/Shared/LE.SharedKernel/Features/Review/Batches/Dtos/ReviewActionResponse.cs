namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>One thing someone did to a batch review.</summary>
public sealed record ReviewActionResponse(string Action, string UserId, string? Subject, string? Comment, DateTimeOffset OccurredAt);

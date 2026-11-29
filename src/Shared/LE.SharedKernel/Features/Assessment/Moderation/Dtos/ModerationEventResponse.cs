namespace LE.SharedKernel.Features.Assessment.Moderation.Dtos;

public sealed record ModerationEventResponse(string Action, string ActorId, string? Comment, DateTimeOffset At, int? SchemeVersion);

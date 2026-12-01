using LE.Domain.Features.Grading.Scripts.Enums;

namespace LE.Application.Features.Grading.Common;

/// <summary>A light projection of a script grade for tallies and lists.</summary>
public sealed record ScriptGradeRow(
    Guid Id,
    Guid RunId,
    Guid ScriptId,
    Guid StudentId,
    string? RegistrationNumber,
    ScriptGradeStatus Status,
    string? StatusDetail,
    decimal TotalMarks,
    decimal MaxMarks,
    int ReviewCount,
    bool IsCurrent,
    int SchemeVersion,
    int PageCount,
    long InputTokens,
    long OutputTokens,
    decimal EstimatedCostUsd,
    DateTimeOffset CreatedAt,
    DateTimeOffset? GradedAt);

namespace LE.Application.Features.ControlPlane.Billing;

/// <summary>A script that was graded successfully, and when.</summary>
public sealed record GradedScript(Guid ScriptId, DateTimeOffset GradedAt);

namespace LE.Domain.Features.Intake.Scripts.Entities;

/// <summary>What was read from one page: whether its QR verified, who and which page it names, and the review image.</summary>
public sealed record PageReading(int PageNumber, bool QrPayloadVerified, Guid? QrStudentId, int? QrPage, string? ImageKey);

namespace LE.Application.Features.Assessment.Booklets.Contracts;

/// <summary>What a booklet QR identifies: workspace (short), exam, scheme version, student and page.</summary>
public sealed record BookletQrPayload(string TenantShort, Guid ExamId, int SchemeVersion, Guid StudentId, int Page);

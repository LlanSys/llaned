using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Reporting.Common;

namespace LE.Domain.Features.Reporting.Marksheets.Entities;

/// <summary>A numbered copy of an offering's results as they were when issued. Nothing changes it; a correction is a new version.</summary>
public class IssuedMarksheet : ReportingEntity
{
    public const int UserIdMaxLength = 128;
    public const int FingerprintMaxLength = 64;

    [SetsRequiredMembers]
    protected IssuedMarksheet()
    {
    }

    public Guid CourseOfferingId
    {
        get; private set;
    }
    public int Version
    {
        get; private set;
    }
    public string IssuedBy { get; private set; } = string.Empty;

    public DateTimeOffset IssuedAt
    {
        get; private set;
    }

    /// <summary>Identifies the results. A different value on today's draft means this copy is out of date.</summary>
    public string Fingerprint { get; private set; } = string.Empty;

    public string ContentJson { get; private set; } = "{}";

    public static IssuedMarksheet Create(Guid courseOfferingId, int version, string issuedBy, DateTimeOffset issuedAt, string fingerprint, string contentJson)
    {
        return new IssuedMarksheet
        {
            Id = Guid.CreateVersion7(),
            CourseOfferingId = courseOfferingId,
            Version = version,
            IssuedBy = issuedBy,
            IssuedAt = issuedAt,
            Fingerprint = fingerprint,
            ContentJson = contentJson
        };
    }
}

namespace LE.Infrastructure.Features.Assessment.Booklets;

/// <summary>Booklet QR signing. Set AssessmentBooklets:QrSigningKey (32+ characters) per environment as a secret.</summary>
public sealed class AssessmentBookletSettings
{
    public const string SectionName = "AssessmentBooklets";
    public const int MinimumKeyLength = 32;

    public string QrSigningKey { get; set; } = string.Empty;
}

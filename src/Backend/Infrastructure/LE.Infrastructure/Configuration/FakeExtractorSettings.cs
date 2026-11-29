using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>Intake:Extraction:Fake. Deterministic answers for tests and CI; no vendor is called.</summary>
public sealed class FakeExtractorSettings
{
    [Range(0.0, 1.0)]
    public decimal Confidence { get; init; } = 0.95m;
}

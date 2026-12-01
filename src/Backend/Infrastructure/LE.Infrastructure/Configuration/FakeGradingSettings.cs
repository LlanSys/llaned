using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>
/// Grading:Fake. Deterministic readings for tests, CI and the local stack; no vendor is called. Exam titles and
/// stems may carry markers that make it refuse, read with low confidence or report a diagram.
/// </summary>
public sealed class FakeGradingSettings
{
    [Range(0.0, 1.0)]
    public decimal Confidence { get; init; } = 0.95m;
}

using LE.Application.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Extraction;

/// <summary>Deterministic answers for tests and CI, one per gradable target. No vendor is called.</summary>
internal sealed class FakeExtractor(IOptions<IntakeSettings> options) : IScriptExtractor
{
    public string Name => "Fake";

    public Task<ScriptExtractionResult> ExtractAsync(ScriptExtractionInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        var confidence = options.Value.Extraction.Fake.Confidence;
        var pages = input.Pages.Count == 0 ? string.Empty : string.Join(',', input.Pages.Select(page => page.PageNumber));
        IReadOnlyList<AnswerReading> answers = input.Anchors.Where(anchor => anchor.IsGradable)
            .Select(anchor => new AnswerReading(anchor.QuestionId, anchor.PartId, anchor.Label, $"Answer to {anchor.Label}", confidence, pages))
            .ToList();

        return Task.FromResult(new ScriptExtractionResult(Name, answers));
    }
}

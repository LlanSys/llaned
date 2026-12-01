using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using LE.Application.Features.Assessment.Grading;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Grading.Scoring;
using LE.Application.Features.Intake.Grading;
using LE.Domain.Features.Grading.Scripts.Entities;

namespace LE.Application.Features.Grading.Processing;

/// <summary>
/// Grades one script: typed objective scripts are scored from their transcription; otherwise one vision call reads
/// every page against the prompt. Invalid output is retried once; a refusal or a second invalid output leaves the
/// script needing review with the reason. Provider failures surface as <see cref="GradingModelException"/>.
/// </summary>
public sealed class ScriptGradingPipeline(IGradingModel model, IGradingPageSource pageSource, IGradingConfiguration configuration)
{
    public const string DeterministicProvider = "Deterministic";

    public async Task<ScriptGradingOutcome> GradeAsync(MarkingSchemeForGrading scheme, ScriptForGrading script, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scheme);
        ArgumentNullException.ThrowIfNull(script);
        var targets = GradingTargets.Build(scheme);
        var maxMarks = targets.Sum(target => target.MaxMarks);
        var policy = configuration.Policy;
        var started = Stopwatch.GetTimestamp();

        if (TypedScriptGrader.TryGrade(targets, script, policy) is { } typed)
        {
            return new ScriptGradingOutcome(typed, maxMarks, null, new GradingAudit(DeterministicProvider, TypedScriptGrader.TextLayerExtractor,
                GradingPrompt.Version, null, 0, 0, 0m, (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds, null));
        }

        var pages = await pageSource.LoadAsync(script, cancellationToken).ConfigureAwait(false);

        if (pages.Count == 0)
        {
            return new ScriptGradingOutcome(GradeAssembler.Unscored(targets, "No page images could be loaded."), maxMarks,
                "No page images could be loaded for this script.",
                new GradingAudit(model.Provider, model.Model, GradingPrompt.Version, null, 0, 0, 0m, 0, null));
        }

        var request = new GradingModelRequest(GradingPrompt.Build(scheme, targets, pages.Count), pages, targets);
        long input = 0;
        long output = 0;
        string? requestId = null;
        string? raw = null;
        string? reviewReason = null;
        IReadOnlyList<ModelAnswerReading>? readings = null;

        for (var attempt = 1; attempt <= 2 && readings is null && reviewReason is null; attempt++)
        {
            var result = await model.GradeAsync(request, cancellationToken).ConfigureAwait(false);
            input += result.InputTokens;
            output += result.OutputTokens;
            requestId = result.RequestId ?? requestId;
            raw = result.Json ?? raw;

            switch (result.Outcome)
            {
                case GradingModelOutcome.Refused:
                    reviewReason = "The model declined to grade this script" + (string.IsNullOrWhiteSpace(result.Detail) ? "." : $" ({result.Detail}).");
                    break;
                case GradingModelOutcome.Truncated:
                    reviewReason = attempt == 2 ? "The model's response was cut off twice." : null;
                    break;
                default:
                    var parsed = GradingResponseParser.Parse(result.Json);
                    readings = parsed.Answers;
                    reviewReason = parsed.IsValid || attempt < 2 ? null : $"{parsed.Error} It was retried once.";
                    break;
            }
        }

        var answers = readings is null ? GradeAssembler.Unscored(targets, reviewReason ?? "The model output could not be used.")
            : GradeAssembler.Assemble(targets, readings, policy);

        var cost = configuration.PriceFor(model.Model).Cost(input, output);
        var audit = new GradingAudit(model.Provider, model.Model, GradingPrompt.Version, requestId, input, output, cost,
            (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds, Compress(raw));

        return new ScriptGradingOutcome(answers, maxMarks, readings is null ? reviewReason ?? "The model output could not be used." : null, audit);
    }

    public static byte[]? Compress(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return null;
        }

        using var buffer = new MemoryStream();

        using (var gzip = new GZipStream(buffer, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(Encoding.UTF8.GetBytes(raw));
        }

        return buffer.ToArray();
    }

    public static string? Decompress(byte[]? compressed)
    {
        if (compressed is null || compressed.Length == 0)
        {
            return null;
        }

        using var gzip = new GZipStream(new MemoryStream(compressed), CompressionMode.Decompress);
        using var reader = new StreamReader(gzip, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}

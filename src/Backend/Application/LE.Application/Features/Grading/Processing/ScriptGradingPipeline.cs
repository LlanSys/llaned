using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using LE.Application.Features.Assessment.Grading;
using LE.Application.Features.ControlPlane.Billing;
using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Grading.Scoring;
using LE.Application.Features.Intake.Grading;
using LE.Domain.Features.Grading.Scripts.Entities;

namespace LE.Application.Features.Grading.Processing;

/// <summary>
/// Grades one script: typed objective scripts are scored from their transcription; otherwise one vision call reads
/// every page against the prompt. Invalid output is retried once; a refusal or a second invalid output leaves the
/// script needing review with the reason. Targets the model left out are asked for once more when the cost limits
/// allow it. Provider failures of the whole-script call surface as <see cref="GradingModelException"/>.
/// </summary>
public sealed class ScriptGradingPipeline(IGradingModel model, IGradingPageSource pageSource, IGradingConfiguration configuration)
{
    public const string DeterministicProvider = "Deterministic";
    public const string FollowUpEmpty = " It was asked for once more.";
    public const string FollowUpFailed = " Asking for it once more failed.";
    public const string FollowUpOverLimit = " It was not asked for again because that could pass the grading cost limit.";

    private const string UnusableOutput = "The model output could not be used.";

    public async Task<ScriptGradingOutcome> GradeAsync(
        MarkingSchemeForGrading scheme,
        ScriptForGrading script,
        FollowUpApproval approveFollowUp,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scheme);
        ArgumentNullException.ThrowIfNull(script);
        ArgumentNullException.ThrowIfNull(approveFollowUp);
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

        var usage = new ModelUsage(await configuration.PriceForAsync(model.Provider, model.Model, cancellationToken).ConfigureAwait(false));
        var (readings, problem) = await ReadAsync(new GradingModelRequest(GradingPrompt.Build(scheme, targets, pages.Count), pages, targets), usage,
            cancellationToken).ConfigureAwait(false);

        var answers = readings is null
            ? GradeAssembler.Unscored(targets, problem ?? UnusableOutput)
            : await AssembleAsync(scheme, targets, pages, readings, policy, usage, approveFollowUp, cancellationToken).ConfigureAwait(false);

        var audit = new GradingAudit(model.Provider, model.Model, GradingPrompt.Version, usage.RequestId, usage.Input, usage.Output, usage.Cost,
            (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds, Compress(usage.Raw));

        return new ScriptGradingOutcome(answers, maxMarks, readings is null ? problem ?? UnusableOutput : null, audit);
    }

    /// <summary>The whole-script call. Invalid or cut-off output is retried once; a refusal is not.</summary>
    private async Task<(IReadOnlyList<ModelAnswerReading>? Readings, string? Problem)> ReadAsync(
        GradingModelRequest request,
        ModelUsage usage,
        CancellationToken cancellationToken)
    {
        string? problem = null;

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var result = await model.GradeAsync(request, cancellationToken).ConfigureAwait(false);
            usage.Add(result);
            usage.RequestId = result.RequestId ?? usage.RequestId;
            usage.Raw = result.Json ?? usage.Raw;

            switch (result.Outcome)
            {
                case GradingModelOutcome.Refused:
                    return (null, "The model declined to grade this script" + (string.IsNullOrWhiteSpace(result.Detail) ? "." : $" ({result.Detail})."));
                case GradingModelOutcome.Truncated:
                    problem = "The model's response was cut off twice.";
                    break;
                default:
                    var parsed = GradingResponseParser.Parse(result.Json);

                    if (parsed.IsValid)
                    {
                        return (parsed.Answers, null);
                    }

                    problem = $"{parsed.Error} It was retried once.";
                    break;
            }
        }

        return (null, problem);
    }

    /// <summary>
    /// Matches the readings to the targets. When some targets have none, they alone are asked for once more if the
    /// cost limits allow it. The readings already paid for are kept whatever happens to that call.
    /// </summary>
    private async Task<IReadOnlyList<AnswerGradeDraft>> AssembleAsync(
        MarkingSchemeForGrading scheme,
        IReadOnlyList<GradingTarget> targets,
        IReadOnlyList<GradingPageImage> pages,
        IReadOnlyList<ModelAnswerReading> readings,
        GradingPolicy policy,
        ModelUsage usage,
        FollowUpApproval approveFollowUp,
        CancellationToken cancellationToken)
    {
        var matched = ReadingLabels.Match(targets, readings).ToArray();
        var missing = Enumerable.Range(0, targets.Count).Where(index => matched[index] is null).ToList();

        if (missing.Count == 0)
        {
            return GradeAssembler.AssembleMatched(targets, matched, policy, GradeAssembler.MissingReading);
        }

        // The whole-script call carried the same pages, so its real input size is a floor for this estimate.
        var (input, output) = configuration.EstimateTokens(pages.Count);
        var estimate = usage.Price.Cost(Math.Max(input, usage.LastInput), output);

        if (!await approveFollowUp(usage.Cost, estimate, cancellationToken).ConfigureAwait(false))
        {
            return GradeAssembler.AssembleMatched(targets, matched, policy, GradeAssembler.MissingReading + FollowUpOverLimit);
        }

        var wanted = missing.Select(index => targets[index]).ToList();
        var request = new GradingModelRequest(GradingPrompt.Build(scheme, wanted, pages.Count, followUp: true), pages, wanted);
        var found = await FollowUpAsync(request, usage, cancellationToken).ConfigureAwait(false);

        if (found is null)
        {
            return GradeAssembler.AssembleMatched(targets, matched, policy, GradeAssembler.MissingReading + FollowUpFailed);
        }

        var recovered = ReadingLabels.Match(wanted, found);

        for (var index = 0; index < missing.Count; index++)
        {
            matched[missing[index]] = recovered[index];
        }

        return GradeAssembler.AssembleMatched(targets, matched, policy, GradeAssembler.MissingReading + FollowUpEmpty);
    }

    /// <summary>One call for the missing targets, never retried. Null when it failed or its output cannot be used.</summary>
    private async Task<IReadOnlyList<ModelAnswerReading>?> FollowUpAsync(GradingModelRequest request, ModelUsage usage, CancellationToken cancellationToken)
    {
        GradingModelResult result;

        try
        {
            result = await model.GradeAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is GradingModelException or UsageNotRecordedException)
        {
            // Failing the script here would throw away, and later pay again for, the readings it already has.
            return null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // A provider timeout, not a shutdown.
            return null;
        }

        usage.Add(result);
        usage.RequestId = string.Join(", ", new[] { usage.RequestId, result.RequestId }.Where(id => !string.IsNullOrWhiteSpace(id)));
        usage.Raw = result.Json is null ? usage.Raw : $"{usage.Raw}\n{result.Json}";
        return result.Outcome == GradingModelOutcome.Completed ? GradingResponseParser.Parse(result.Json).Answers : null;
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

    /// <summary>What the script's calls used so far, for the cost check and the audit.</summary>
    private sealed class ModelUsage(ModelPrice price)
    {
        public ModelPrice Price { get; } = price;

        public decimal Cost => Price.Cost(Input, Output);

        public long Input
        {
            get; private set;
        }

        public long Output
        {
            get; private set;
        }

        public long LastInput
        {
            get; private set;
        }

        public string? RequestId
        {
            get; set;
        }

        public string? Raw
        {
            get; set;
        }

        public void Add(GradingModelResult result)
        {
            Input += result.InputTokens;
            Output += result.OutputTokens;
            LastInput = result.InputTokens;
        }
    }
}

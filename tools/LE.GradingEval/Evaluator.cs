using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using LE.Application.Features.Assessment.Grading;
using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Grading.Processing;
using LE.Application.Features.Intake.Grading;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Contracts.Implementations.Common.Aws;
using LE.Infrastructure.Features.Grading;
using LE.Infrastructure.Features.Grading.Models;
using LE.Infrastructure.Features.Intake.Reading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace LE.GradingEval;

/// <summary>Renders each script, grades it through the production pipeline and compares the result with the lecturer's marks.</summary>
internal sealed class Evaluator(EvaluationOptions options)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<EvaluationReport> RunAsync(CancellationToken cancellationToken)
    {
        var settings = LoadSettings();
        var gradingOptions = Options.Create(settings);
        var model = CreateModel(gradingOptions);
        var configuration = new GradingConfiguration(gradingOptions, new PublishedPrices(), TimeProvider.System);
        var scheme = JsonSerializer.Deserialize<MarkingSchemeForGrading>(await File.ReadAllTextAsync(options.Scheme, cancellationToken).ConfigureAwait(false),
            JsonOptions) ?? throw new InvalidDataException("The scheme file is empty.");

        var marks = ReadMarks(options.Marks);
        var answers = new List<AnswerComparison>();
        long input = 0;
        long output = 0;
        var cost = 0m;
        var timer = Stopwatch.StartNew();
        var files = Directory.GetFiles(options.Scripts, "*.pdf").Order(StringComparer.OrdinalIgnoreCase).ToList();

        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            var pdf = await File.ReadAllBytesAsync(file, cancellationToken).ConfigureAwait(false);
            var pages = Render(pdf, settings.MaxImageEdge);
            var script = new ScriptForGrading(Guid.CreateVersion7(), Guid.CreateVersion7(), name, pages.Count, name,
                Convert.ToHexString(SHA256.HashData(pdf)), pdf.Length, null, [], []);

            var outcome = await new ScriptGradingPipeline(model, new FixedPages(pages), configuration)
                .GradeAsync(scheme, script, ApproveFollowUpAsync, cancellationToken).ConfigureAwait(false);

            input += outcome.Audit.InputTokens;
            output += outcome.Audit.OutputTokens;
            cost += outcome.Audit.EstimatedCostUsd;
            Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"{name}: {outcome.Answers.Sum(answer => answer.Score):0.##}/{outcome.MaxMarks:0.##}{(outcome.ReviewReason is null ? string.Empty : " - " + outcome.ReviewReason)}"));

            foreach (var answer in outcome.Answers)
            {
                var lecturer = marks.FirstOrDefault(mark => string.Equals(mark.Script, name, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(mark.Label, answer.Label, StringComparison.OrdinalIgnoreCase));

                if (lecturer is not null)
                {
                    answers.Add(new AnswerComparison(name, answer.Label, lecturer.Marks, answer.Score, answer.MaxMarks, answer.NeedsReview));
                }
            }
        }

        return new EvaluationReport(model.Provider, model.Model, answers, input, output, cost, timer.Elapsed, files.Count);

        Task<bool> ApproveFollowUpAsync(decimal spent, decimal estimate, CancellationToken token)
        {
            return Task.FromResult(GradingCostGuard.Check(cost + spent, 0m, estimate, configuration.MaxRunCostUsd, null) is null);
        }
    }

    private GradingSettings LoadSettings()
    {
        var builder = new ConfigurationBuilder();

        if (options.Settings is { } file)
        {
            builder.AddJsonFile(Path.GetFullPath(file), optional: false);
        }

        var configuration = builder.AddEnvironmentVariables().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Grading:Provider"] = options.Provider,
            ["Grading:Model"] = options.Model ?? string.Empty
        }).Build();

        return configuration.GetSection(GradingSettings.SectionName).Get<GradingSettings>() ?? new GradingSettings();
    }

    private static GradingModelRouter CreateModel(IOptions<GradingSettings> settings)
    {
        var claude = new ClaudeClientFactory();
        return new GradingModelRouter(settings, new FakeGradingModel(settings), new AnthropicApiGradingModel(settings, claude),
            new BedrockClaudeGradingModel(settings, claude), new NovaGradingModel(settings, new AwsServiceClientFactory()),
            new FoundryClaudeGradingModel(settings, claude));
    }

    private static List<GradingPageImage> Render(byte[] pdf, int maxEdge)
    {
        return new PdfiumPageReader().Render(pdf, 200, 60)
            .Select((page, index) =>
            {
                var fitted = GrayImageScaler.FitWithin(page, maxEdge);
                return new GradingPageImage(index + 1, PngEncoder.EncodeGray(fitted.Pixels, fitted.Width, fitted.Height), fitted.Width, fitted.Height);
            })
            .ToList();
    }

    private static List<LecturerMark> ReadMarks(string path)
    {
        var marks = new List<LecturerMark>();

        foreach (var line in File.ReadAllLines(path).Skip(1).Where(line => !string.IsNullOrWhiteSpace(line)))
        {
            var cells = line.Split(',');

            if (cells.Length < 3 || !decimal.TryParse(cells[^1].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
            {
                throw new InvalidDataException($"Cannot read the marks line '{line}'. Expected script,label,marks.");
            }

            marks.Add(new LecturerMark(cells[0].Trim(), string.Join(',', cells[1..^1]).Trim(), value));
        }

        return marks;
    }

    private sealed class FixedPages(IReadOnlyList<GradingPageImage> pages) : IGradingPageSource
    {
        public Task<IReadOnlyList<GradingPageImage>> LoadAsync(ScriptForGrading script, CancellationToken cancellationToken)
        {
            return Task.FromResult(pages);
        }

        public Task<GradingPageImage?> LoadPageAsync(ScriptForGrading script, int pageNumber, CancellationToken cancellationToken)
        {
            return Task.FromResult(pages.FirstOrDefault(page => page.PageNumber == pageNumber));
        }
    }
}

using System.Text.Json;

namespace LE.GradingEval;

/// <summary>
/// Grades a folder of marked scripts with a chosen provider and model and reports agreement with the lecturer:
/// exact matches, mean absolute error per question, answers flagged for review, tokens, cost and time.
/// </summary>
internal static class Program
{
    private const string Usage = """
        Usage:
          LE.GradingEval run --scripts <folder of PDFs> --marks <marks.csv> --scheme <scheme.json> [--provider <name>] [--model <id>] [--settings <file.json>] [--out <report.csv>]
          LE.GradingEval sample <folder>

        Providers: Fake, AnthropicApi, BedrockClaude, BedrockNova, FoundryClaude (default Fake). Credentials come from
        --settings (a Grading section like appsettings.json) or environment variables such as Grading__AnthropicApi__ApiKey
        and the standard AWS variables. marks.csv has the columns script,label,marks, where script is the PDF file name.
        """;

    private static async Task<int> Main(string[] args)
    {
        if (args is ["sample", var folder])
        {
            SampleFiles.Write(folder);
            Console.WriteLine($"Wrote scheme.json and marks.csv to {Path.GetFullPath(folder)}. Put the matching script PDFs beside them.");
            return 0;
        }

        if (args.Length == 0 || args[0] != "run" || EvaluationOptions.Parse(args[1..]) is not { } options)
        {
            Console.Error.WriteLine(Usage);
            return 2;
        }

        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };

        try
        {
            var report = await new Evaluator(options).RunAsync(cancellation.Token).ConfigureAwait(false);
            report.Print(Console.Out);

            if (options.Output is { } output)
            {
                await File.WriteAllTextAsync(output, report.ToCsv(), cancellation.Token).ConfigureAwait(false);
                Console.WriteLine($"Per-answer results written to {Path.GetFullPath(output)}.");
            }

            return 0;
        }
        catch (Exception exception) when (exception is IOException or JsonException or InvalidDataException or InvalidOperationException)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }
}

namespace LE.Application.Features.Intake.Contracts;

/// <summary>Reads answers from a script's pages and assigns them to the exam's gradable targets.</summary>
public interface IScriptExtractor
{
    string Name
    {
        get;
    }

    Task<ScriptExtractionResult> ExtractAsync(ScriptExtractionInput input, CancellationToken cancellationToken);
}

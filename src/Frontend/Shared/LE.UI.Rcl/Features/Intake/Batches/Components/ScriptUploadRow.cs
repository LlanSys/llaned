using Microsoft.AspNetCore.Components.Forms;

namespace LE.UI.Rcl.Features.Intake.Batches.Components;

/// <summary>One file in the upload panel and its upload state (Queued, Uploading, Uploaded or Failed).</summary>
public sealed class ScriptUploadRow(IBrowserFile file)
{
    public IBrowserFile File { get; } = file;

    public string State { get; set; } = "Queued";

    public string? Message
    {
        get; set;
    }
}

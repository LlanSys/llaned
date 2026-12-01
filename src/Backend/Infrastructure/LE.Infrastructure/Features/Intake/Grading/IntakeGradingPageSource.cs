using System.Security.Cryptography;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Intake.Contracts;
using LE.Application.Features.Intake.Grading;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.Intake.Reading;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Grading;

/// <summary>
/// Intake's page images for grading, downscaled to Grading:MaxImageEdge. A page whose stored image is missing or
/// unreadable is rendered again from the original PDF (whose checksum must still match); PDFium rendering stays
/// behind the reader's lock.
/// </summary>
internal sealed partial class IntakeGradingPageSource(
    IIntakeScriptStorage storage,
    IOptions<GradingSettings> gradingOptions,
    IOptions<IntakeSettings> intakeOptions,
    IOptions<IntakeScriptSettings> scriptOptions,
    ILogger<IntakeGradingPageSource> logger) : IGradingPageSource
{
    public async Task<IReadOnlyList<GradingPageImage>> LoadAsync(ScriptForGrading script, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(script);
        var numbers = script.Pages.Count > 0
            ? script.Pages.Select(page => page.PageNumber).Order().ToList()
            : Enumerable.Range(1, Math.Max(0, script.PageCount)).ToList();

        var images = new List<GradingPageImage>();
        List<GrayImage>? rendered = null;

        foreach (var number in numbers.Take(scriptOptions.Value.MaxPages))
        {
            var stored = await LoadStoredAsync(script, number, cancellationToken).ConfigureAwait(false);

            if (stored is null)
            {
                rendered ??= await RenderAsync(script, cancellationToken).ConfigureAwait(false);
                stored = number <= rendered.Count ? rendered[number - 1] : null;
            }

            if (stored is not null)
            {
                images.Add(Encode(number, stored));
            }
        }

        return images;
    }

    public async Task<GradingPageImage?> LoadPageAsync(ScriptForGrading script, int pageNumber, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(script);

        if (pageNumber < 1 || pageNumber > Math.Max(script.PageCount, script.Pages.Count))
        {
            return null;
        }

        var stored = await LoadStoredAsync(script, pageNumber, cancellationToken).ConfigureAwait(false);

        if (stored is null)
        {
            var rendered = await RenderAsync(script, cancellationToken).ConfigureAwait(false);
            stored = pageNumber <= rendered.Count ? rendered[pageNumber - 1] : null;
        }

        return stored is null ? null : Encode(pageNumber, stored);
    }

    private GradingPageImage Encode(int pageNumber, GrayImage image)
    {
        var fitted = GrayImageScaler.FitWithin(image, gradingOptions.Value.MaxImageEdge);
        return new GradingPageImage(pageNumber, PngEncoder.EncodeGray(fitted.Pixels, fitted.Width, fitted.Height), fitted.Width, fitted.Height);
    }

    private async Task<GrayImage?> LoadStoredAsync(ScriptForGrading script, int pageNumber, CancellationToken cancellationToken)
    {
        var key = script.Pages.FirstOrDefault(page => page.PageNumber == pageNumber)?.ImageKey;

        if (key is null)
        {
            return null;
        }

        var bytes = await ReadAsync(key, long.MaxValue, cancellationToken).ConfigureAwait(false);
        return bytes is null ? null : GrayPngDecoder.TryDecode(bytes);
    }

    /// <summary>Renders every page from the original once its size and checksum still match; empty when it does not.</summary>
    private async Task<List<GrayImage>> RenderAsync(ScriptForGrading script, CancellationToken cancellationToken)
    {
        var pdf = await ReadAsync(script.OriginalKey, scriptOptions.Value.MaxFileBytes, cancellationToken).ConfigureAwait(false);

        if (pdf is null || pdf.Length != script.SizeBytes
            || !string.Equals(Convert.ToHexString(SHA256.HashData(pdf)), script.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            LogOriginalUnavailable(logger, script.ScriptId);
            return [];
        }

        return ScriptPdfReader.RenderGray(pdf, intakeOptions.Value.Extraction.RenderDpi, scriptOptions.Value.MaxPages)
            .Select(page => new GrayImage(page.Gray, page.Width, page.Height))
            .ToList();
    }

    private async Task<byte[]?> ReadAsync(string key, long maxBytes, CancellationToken cancellationToken)
    {
        var stream = await storage.OpenAsync(key, cancellationToken).ConfigureAwait(false);

        if (stream is null)
        {
            return null;
        }

        await using var lifetime = stream.ConfigureAwait(false);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        return buffer.Length > maxBytes ? null : buffer.ToArray();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Script {ScriptId} original is missing or changed; its pages cannot be rendered for grading.")]
    private static partial void LogOriginalUnavailable(ILogger logger, Guid scriptId);
}

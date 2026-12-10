using LE.SharedKernel.Features.Review.Scripts.Dtos;

namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>A change applied on the device: the script after it, or why it cannot be made.</summary>
public sealed record LocalResult(ReviewScriptDetailResponse? Script, string? Error)
{
    public static LocalResult Done(ReviewScriptDetailResponse script)
    {
        return new LocalResult(script, null);
    }

    public static LocalResult Refused(string error)
    {
        return new LocalResult(null, error);
    }
}

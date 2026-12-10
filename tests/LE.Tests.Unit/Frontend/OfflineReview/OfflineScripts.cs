using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;

namespace LE.Tests.Unit.Frontend.OfflineReview;

/// <summary>Scripts as the offline bundle brings them, for the offline marking tests.</summary>
internal static class OfflineScripts
{
    public static readonly Guid First = Guid.CreateVersion7();
    public static readonly Guid Second = Guid.CreateVersion7();

    public static ReviewAnswerResponse Answer(Guid id, decimal? suggested, decimal? final = null, bool flagged = false, string decision = "Pending")
    {
        return new ReviewAnswerResponse(id, "Q" + id.ToString("N")[..2], 10m, suggested, flagged, flagged ? "Low confidence" : null, final, decision,
            null, null, null, null, null, null, []);
    }

    public static ReviewScriptDetailResponse Script(Guid id, string version, params ReviewAnswerResponse[] answers)
    {
        return new ReviewScriptDetailResponse(id, Guid.Empty, version, "b1", "Reviewing", "Final Exam", "CSC 101", "REG/1", "Amina Otieno",
            "InReview", false, false, true, false, answers.Sum(answer => answer.FinalMark ?? 0m), 20m, 2, answers, null, null, "Raise", "Check",
            new ReviewPermissionsResponse(CanMark: true, CanModerate: true, CanRelease: true, CanReopen: true, HelpedMark: false));
    }
}

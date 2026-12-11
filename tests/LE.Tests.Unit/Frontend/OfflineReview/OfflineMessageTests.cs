using System.Globalization;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.UI.Rcl.Features.Review.Offline.Model;
using LE.UI.Rcl.Features.Review.Offline.Services;

namespace LE.Tests.Unit.Frontend.OfflineReview;

/// <summary>
/// What the lecturer reads after a sync, and how an administrator tells two offline copies of the same exam apart.
/// </summary>
public sealed class OfflineMessageTests
{
    private const string NotAllowed = "You are not allowed to mark offline. Ask your Review administrator.";

    [Fact]
    public void ASyncListsOnlyWhatHappened()
    {
        Assert.Equal("Synced: 1 change accepted.", OfflineText.SyncSummary(1, 0, 0, [], []));
        Assert.Equal("Synced: 2 changes accepted, 1 conflict to settle, 3 refused.", OfflineText.SyncSummary(2, 1, 3, [], []));
        Assert.Equal("Synced. Nothing was waiting to send.", OfflineText.SyncSummary(0, 0, 0, [], []));
    }

    [Fact]
    public void BatchesRemovedForOneReasonShareOneSentenceWithOneFullStop()
    {
        var message = OfflineText.SyncSummary(0, 0, 0, [new OfflineRemoval("CSC 301", NotAllowed), new OfflineRemoval("CSC 301", NotAllowed)], []);

        Assert.Equal("Synced. 2 offline batches (CSC 301) were removed from this device: you are not allowed to mark offline. Ask your Review administrator.",
            message);
    }

    [Fact]
    public void EachReasonGetsItsOwnSentence()
    {
        var message = OfflineText.SyncSummary(1, 0, 0, [new OfflineRemoval("CSC 301", "Returned online."), new OfflineRemoval("MAT 210", null)],
            ["The server refused the sync."]);

        Assert.Equal(
            "Synced: 1 change accepted. CSC 301 was removed from this device: returned online. MAT 210 was removed from this device: the offline copy ended. "
            + "The server refused the sync.",
            message);
    }

    [Theory]
    [InlineData(true, 0, 0, 0, false)]
    [InlineData(false, 0, 0, 0, true)]
    [InlineData(true, 1, 0, 0, true)]
    [InlineData(true, 0, 1, 0, true)]
    [InlineData(true, 0, 0, 1, true)]
    public void ASyncNeedsAttentionWhenItDidNotAllGoThrough(bool reached, int conflicts, int refused, int wiped, bool attention)
    {
        Assert.Equal(attention, new OfflineSyncReport(reached, "message", 1, conflicts, refused, wiped).NeedsAttention);
    }

    [Fact]
    public void ACopyNamesItsSitting()
    {
        var due = new DateTimeOffset(2026, 12, 2, 10, 25, 0, TimeSpan.Zero);

        Assert.Equal("Sitting 01 Dec 2026", Sitting(Copy("Upload", new DateOnly(2026, 12, 1), null)));
        Assert.Equal("Student submissions due 02 Dec 2026 10:25 +00:00", Sitting(Copy("StudentSubmission", new DateOnly(2026, 12, 1), due)));
        Assert.Null(Sitting(Copy(null, null, null)));
    }

    private static string? Sitting(OfflineCheckoutResponse copy)
    {
        return OfflineText.Sitting(copy, date => date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture),
            instant => instant.ToString("dd MMM yyyy HH:mm zzz", CultureInfo.InvariantCulture));
    }

    private static OfflineCheckoutResponse Copy(string? source, DateOnly? sitting, DateTimeOffset? due)
    {
        var at = new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);
        return new OfflineCheckoutResponse(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "CAT 1", "CSC 301", "user", "Laptop", at, at.AddDays(14), null,
            "Active", null, source, sitting, due);
    }
}

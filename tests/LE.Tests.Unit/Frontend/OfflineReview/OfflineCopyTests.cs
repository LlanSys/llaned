using LE.UI.Rcl.Features.Review.Offline.Model;

namespace LE.Tests.Unit.Frontend.OfflineReview;

/// <summary>
/// A copy on the device is Active until its time is up, then Expired (locked, sync only); a copy the server ended is
/// shown as being wiped. The PIN and the space check guard the download.
/// </summary>
public sealed class OfflineCopyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(OfflineCopy.Active, 1, OfflineCopy.Active, true)]
    [InlineData(OfflineCopy.Active, -1, OfflineCopy.Expired, false)]
    [InlineData(OfflineCopy.Expired, 1, OfflineCopy.Expired, false)]
    [InlineData(OfflineCopy.Revoked, 1, OfflineCopy.Revoked, false)]
    [InlineData(OfflineCopy.Returned, 1, OfflineCopy.Revoked, false)]
    public void TheStateFollowsTheServerAndTheClock(string status, int hoursLeft, string state, bool canEdit)
    {
        var copy = new OfflineCopy
        {
            Status = status,
            ExpiresAt = Now.AddHours(hoursLeft),
            Batch = null
        };

        Assert.Equal(state, copy.State(Now));
        Assert.False(copy.CanEdit(Now));
        copy.Batch = Downloaded();
        Assert.Equal(canEdit, copy.CanEdit(Now));
    }

    [Theory]
    [InlineData("123456", "123456", null)]
    [InlineData("12345678901234567890", "12345678901234567890", null)]
    [InlineData("12345", "12345", "Use 6 or more digits.")]
    [InlineData("12345a", "12345a", "Use 6 or more digits.")]
    [InlineData("١٢٣٤٥٦", "١٢٣٤٥٦", "Use 6 or more digits.")]
    [InlineData("123456", "123457", "The two PINs do not match.")]
    [InlineData(null, null, "Use 6 or more digits.")]
    public void APinIsSixOrMoreDigitsTypedTwice(string? pin, string? confirm, string? error)
    {
        Assert.Equal(error, OfflinePin.Check(pin, confirm));
    }

    [Fact]
    public void ABatchFitsWhenTheBrowserHasRoomOrSaysNothing()
    {
        var needed = OfflineSpace.Estimate(scripts: 40, pages: 160);

        Assert.Equal((40 * OfflineSpace.BytesPerScript) + (160 * OfflineSpace.BytesPerPage), needed);
        Assert.True(OfflineSpace.Fits(needed, usage: 0, quota: needed));
        Assert.False(OfflineSpace.Fits(needed, usage: 1, quota: needed));
        Assert.True(OfflineSpace.Fits(needed, usage: 0, quota: 0));
        Assert.Equal("123 MB", OfflineSpace.Megabytes(122_400_000));
        Assert.Equal("1 MB", OfflineSpace.Megabytes(0));
    }

    private static LE.SharedKernel.Features.Review.Batches.Dtos.ReviewBatchDetailResponse Downloaded()
    {
        return new LE.SharedKernel.Features.Review.Batches.Dtos.ReviewBatchDetailResponse(
            null!, "b1", null, [], [], [], new LE.SharedKernel.Features.Review.Batches.Dtos.ReviewPermissionsResponse(true, false, false, false, false));
    }
}

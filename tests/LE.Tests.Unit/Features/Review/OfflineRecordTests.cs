using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Features.Review.Offline.Enums;
using static LE.Tests.Unit.Features.Review.ReviewTestData;

namespace LE.Tests.Unit.Features.Review;

public sealed class OfflineRecordTests
{
    private static readonly string Hash = new('c', 64);

    [Fact]
    public void ADeviceKeepsOnlyItsTokenHash()
    {
        var device = OfflineDevice.Register(Marker, null, Hash, Now);

        Assert.Equal(Hash, device.TokenHash);
        Assert.Equal("This browser", device.Label);
        Assert.True(device.BelongsTo(Marker));
        Assert.False(device.BelongsTo(Moderator));
        Assert.Throws<ReviewRuleException>(() => OfflineDevice.Register(Marker, null, "raw-token", Now));

        device.Seen(Now.AddHours(1));
        Assert.Equal(Now.AddHours(1), device.LastSeenAt);
    }

    [Fact]
    public void ADeviceGetsOneWipeReportKeyKeptOnlyAsAHash()
    {
        var device = OfflineDevice.Register(Marker, null, Hash, Now);
        Assert.False(device.HasWipeKey);
        Assert.Throws<ReviewRuleException>(() => device.SetWipeKey("raw-key"));

        device.SetWipeKey(new string('d', 64));

        Assert.Equal(new string('d', 64), device.WipeKeyHash);
        Assert.Throws<ReviewRuleException>(() => device.SetWipeKey(new string('e', 64)));
    }

    [Fact]
    public void AReceiptRemembersTheVersionAChangeProduced()
    {
        var receipt = OfflineSyncReceipt.Record(Guid.NewGuid(), "key-1", Guid.NewGuid(), "v1", Now);

        Assert.Null(receipt.ResultVersion);
        receipt.Completed("v2");
        Assert.Equal("v2", receipt.ResultVersion);
        Assert.Throws<ReviewRuleException>(() => OfflineSyncReceipt.Record(Guid.NewGuid(), new string('k', 65), Guid.NewGuid(), "v1", Now));
        Assert.Throws<ReviewRuleException>(() => OfflineSyncReceipt.Record(Guid.NewGuid(), "key", Guid.NewGuid(), " ", Now));
    }

    [Fact]
    public void ABlockNamesTheLecturer()
    {
        var block = OfflineMarkingBlock.Create("  lecturer-9 ", Moderator, "Lost laptop", Now);

        Assert.Equal("lecturer-9", block.UserId);
        Assert.Equal(Moderator, block.BlockedBy);
        Assert.Throws<ReviewRuleException>(() => OfflineMarkingBlock.Create(" ", Moderator, null, Now));
    }

    [Fact]
    public void AuditEntriesCarryTheCopyAndTheCounts()
    {
        var checkout = OfflineCheckout.Issue(Guid.NewGuid(), Marker, null, Hash, Now);
        var synced = OfflineAuditEntry.Synced(checkout, Marker, 3, 1, 2, Now);

        Assert.Equal(OfflineAuditKind.Synced, synced.Kind);
        Assert.Equal(checkout.Id, synced.CheckoutId);
        Assert.Equal(checkout.BatchReviewId, synced.BatchReviewId);
        Assert.Equal((3, 1, 2), (synced.Applied, synced.Conflicted, synced.Refused));
        Assert.Equal(OfflineAuditKind.NoticeAccepted, OfflineAuditEntry.NoticeAccepted(Marker, Now).Kind);
    }
}

using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Features.Review.Offline.Enums;
using static LE.Tests.Unit.Features.Review.ReviewTestData;

namespace LE.Tests.Unit.Features.Review;

public sealed class OfflineCheckoutTests
{
    private static readonly string CodeHash = new('a', 64);
    private static readonly string OtherHash = new('b', 64);

    [Fact]
    public void ACheckoutLastsFourteenDaysAndItsCodeOneMinute()
    {
        var checkout = Issue();

        Assert.Equal(OfflineCheckoutStatus.Active, checkout.Status);
        Assert.Equal(Now.AddDays(14), checkout.ExpiresAt);
        Assert.Equal(Now.AddSeconds(60), checkout.CodeExpiresAt);
        Assert.False(checkout.IsCollected);
        Assert.True(checkout.HoldsBatch(Now));
    }

    [Fact]
    public void TheCodeWorksOnceForOneDevice()
    {
        var checkout = Issue();
        var device = Guid.NewGuid();

        checkout.Collect(device, CodeHash, Now.AddSeconds(10));

        Assert.True(checkout.IsOn(device));
        Assert.False(checkout.IsOn(Guid.NewGuid()));
        Assert.Null(checkout.CodeHash);
        Assert.Throws<ReviewRuleException>(() => checkout.Collect(Guid.NewGuid(), CodeHash, Now.AddSeconds(20)));
    }

    [Fact]
    public void AWrongOrLateCodeIsRefused()
    {
        Assert.Throws<ReviewRuleException>(() => Issue().Collect(Guid.NewGuid(), OtherHash, Now));
        Assert.Throws<ReviewRuleException>(() => Issue().Collect(Guid.NewGuid(), CodeHash, Now.AddSeconds(60)));
    }

    [Fact]
    public void ACodeNeverExchangedEndsTheCopy()
    {
        var checkout = Issue();

        Assert.True(checkout.CheckExpiry(Now.AddMinutes(2)));
        Assert.Equal(OfflineCheckoutStatus.Revoked, checkout.Status);
        Assert.False(checkout.HoldsBatch(Now.AddMinutes(2)));
    }

    [Fact]
    public void SyncingWhileActiveRenewsForFourteenDays()
    {
        var checkout = Collected();
        var later = Now.AddDays(10);

        Assert.False(checkout.CheckExpiry(later));
        Assert.True(checkout.RecordSync(later));
        Assert.Equal(later.AddDays(14), checkout.ExpiresAt);
        Assert.Equal(later, checkout.LastSyncAt);
        Assert.Equal(OfflineCheckoutStatus.Active, checkout.Status);
    }

    [Fact]
    public void AnExpiredCopySyncsOnceAndIsThenReturned()
    {
        var checkout = Collected();
        var late = Now.AddDays(15);

        Assert.True(checkout.CheckExpiry(late));
        Assert.Equal(OfflineCheckoutStatus.Expired, checkout.Status);
        Assert.True(checkout.CanSync);
        Assert.False(checkout.HoldsBatch(late));

        Assert.False(checkout.RecordSync(late));
        Assert.Equal(OfflineCheckoutStatus.Returned, checkout.Status);
        Assert.True(checkout.MustWipe);
        Assert.Throws<ReviewRuleException>(() => checkout.RecordSync(late));
    }

    [Fact]
    public void RevokingEndsAccessAndAsksForOneWipe()
    {
        var checkout = Collected();

        checkout.Revoke("You are no longer on this course.", Now);

        Assert.Equal(OfflineCheckoutStatus.Revoked, checkout.Status);
        Assert.Equal("You are no longer on this course.", checkout.Reason);
        Assert.False(checkout.CanSync);
        Assert.True(checkout.RecordWipeSent(Now));
        Assert.False(checkout.RecordWipeSent(Now));
        Assert.True(checkout.RecordWiped(Now));
        Assert.False(checkout.RecordWiped(Now));
        Assert.Throws<ReviewRuleException>(() => checkout.Revoke("again", Now));
    }

    [Fact]
    public void AnActiveCopyIsNotWiped()
    {
        var checkout = Collected();

        Assert.False(checkout.MustWipe);
        Assert.False(checkout.RecordWipeSent(Now));
    }

    [Fact]
    public void ReturningEndsTheCopy()
    {
        var checkout = Collected();

        checkout.Return(Now);

        Assert.Equal(OfflineCheckoutStatus.Returned, checkout.Status);
        Assert.Throws<ReviewRuleException>(() => checkout.Return(Now));
    }

    [Fact]
    public void ACheckoutNeedsABatchAUserAndAHashedCode()
    {
        Assert.Throws<ReviewRuleException>(() => OfflineCheckout.Issue(Guid.Empty, Marker, null, CodeHash, Now));
        Assert.Throws<ReviewRuleException>(() => OfflineCheckout.Issue(Guid.NewGuid(), " ", null, CodeHash, Now));
        Assert.Throws<ReviewRuleException>(() => OfflineCheckout.Issue(Guid.NewGuid(), Marker, null, "plain-code", Now));
    }

    [Fact]
    public void TheCheckoutBelongsToItsLecturer()
    {
        var checkout = Issue();

        Assert.True(checkout.BelongsTo(Marker));
        Assert.False(checkout.BelongsTo(Moderator));
    }

    [Fact]
    public void AWipeOnTheDeviceEndsALiveCopyOnce()
    {
        var checkout = Collected();

        Assert.True(checkout.RecordWipedOnDevice("Wiped on the device after 5 wrong PINs.", Now.AddDays(1)));

        Assert.Equal(OfflineCheckoutStatus.Revoked, checkout.Status);
        Assert.Equal("Wiped on the device after 5 wrong PINs.", checkout.Reason);
        Assert.Equal(Now.AddDays(1), checkout.WipedAt);
        Assert.False(checkout.HoldsBatch(Now.AddDays(1)));
        Assert.False(checkout.RecordWipedOnDevice("Again.", Now.AddDays(2)));
        Assert.Equal(Now.AddDays(1), checkout.WipedAt);
    }

    [Fact]
    public void AWipeOnTheDeviceConfirmsACopyThatAlreadyEnded()
    {
        var checkout = Collected();
        checkout.Revoke("An administrator revoked this copy.", Now);

        Assert.True(checkout.RecordWipedOnDevice("Wiped on the device after 5 wrong PINs.", Now.AddHours(1)));

        Assert.Equal(("An administrator revoked this copy.", Now), (checkout.Reason, checkout.EndedAt));
        Assert.Equal(Now.AddHours(1), checkout.WipedAt);
    }

    [Fact]
    public void AnExpiredCopyWipedOnTheDeviceCanNoLongerSync()
    {
        var checkout = Collected();
        checkout.CheckExpiry(Now.AddDays(15));

        checkout.RecordWipedOnDevice("Wiped on the device after 5 wrong PINs.", Now.AddDays(15));

        Assert.False(checkout.CanSync);
        Assert.Throws<ReviewRuleException>(() => checkout.RecordSync(Now.AddDays(15)));
    }

    private static OfflineCheckout Issue()
    {
        return OfflineCheckout.Issue(Guid.NewGuid(), Marker, "Laptop", CodeHash, Now);
    }

    private static OfflineCheckout Collected()
    {
        var checkout = Issue();
        checkout.Collect(Guid.NewGuid(), CodeHash, Now);
        return checkout;
    }
}

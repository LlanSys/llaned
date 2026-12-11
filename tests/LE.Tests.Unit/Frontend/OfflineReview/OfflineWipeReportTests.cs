using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Features.Shared.Common.Enums;
using LE.UI.Rcl.Features.Review.Offline.Model;

namespace LE.Tests.Unit.Frontend.OfflineReview;

/// <summary>
/// The browser's rules for getting a batch back after losing the device: when a wipe report key can be forgotten, which
/// copy is in the way, and when the Take Offline dialog offers to replace it.
/// </summary>
public sealed class OfflineWipeReportTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AReportTheServerTookIsForgotten()
    {
        Assert.True(OfflineWipeReports.Settled(AppResponses.Success(new OfflineWipeReportResponse(Guid.CreateVersion7(), 1))));
        Assert.True(OfflineWipeReports.Settled(AppResponses.Success(new OfflineWipeReportResponse(Guid.CreateVersion7(), 0))));
    }

    [Fact]
    public void AKeyTheServerDoesNotKnowIsForgottenRatherThanSentForever()
    {
        Assert.True(OfflineWipeReports.Settled(AppResponses.NotFound<OfflineWipeReportResponse>("This wipe report is not recognised.")));
        Assert.True(OfflineWipeReports.Settled(AppResponses.Failure<OfflineWipeReportResponse>(
            AppError.Validation(new Dictionary<string, string[]> { ["WipeKey"] = ["The wipe report is not valid."] }))));
    }

    [Fact]
    public void AReportThatDidNotGetThroughIsKeptForNextTime()
    {
        Assert.False(OfflineWipeReports.Settled(AppResponses.Failure<OfflineWipeReportResponse>(AppError.DependencyUnavailable("Unreachable"))));
        Assert.False(OfflineWipeReports.Settled(AppResponses.Failure<OfflineWipeReportResponse>(new AppError(ErrorType.Conflict, "CONFLICT", "Busy"))));
        Assert.False(OfflineWipeReports.Settled(AppResponses.Failure<OfflineWipeReportResponse>(AppError.Unexpected())));
    }

    [Fact]
    public void OnlyAnActiveUnexpiredCopyIsInTheWay()
    {
        Assert.Null(OfflineWipeReports.Holding([Copy("Revoked", Now.AddDays(3)), Copy("Active", Now.AddMinutes(-1)), Copy("Expired", Now.AddDays(1))], Now));

        var holding = OfflineWipeReports.Holding([Copy("Revoked", Now.AddDays(3)), Copy("Active", Now.AddDays(2), "Old laptop")], Now);

        Assert.Equal("Old laptop", holding?.DeviceLabel);
    }

    [Fact]
    public void TheReplaceOfferFollowsOnlyTheHeldElsewhereRefusal()
    {
        Assert.True(OfflineWipeReports.IsHeldElsewhere(Conflict(OfflineMarking.HeldElsewhere)));
        Assert.False(OfflineWipeReports.IsHeldElsewhere(Conflict("Someone else changed this record.")));
        Assert.False(OfflineWipeReports.IsHeldElsewhere(AppResponses.Failure<TakeOfflineResponse>(OfflineMarking.HeldElsewhere)));
        Assert.False(OfflineWipeReports.IsHeldElsewhere(AppResponses.Failure<TakeOfflineResponse>(AppError.Forbidden("Offline marking is turned off."))));
    }

    private static AppResponse<TakeOfflineResponse> Conflict(string message)
    {
        return AppResponses.Failure<TakeOfflineResponse>(new AppError(ErrorType.Conflict, "CONFLICT", message)) with
        {
            Message = message
        };
    }

    private static OfflineCheckoutResponse Copy(string status, DateTimeOffset expiresAt, string label = "Laptop")
    {
        return new OfflineCheckoutResponse(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Final Exam", "CSC 101", "marker-1", label,
            Now.AddDays(-1), expiresAt, null, status, null, null, null, null);
    }
}

using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Billing.Pricing;

namespace LE.Tests.Unit.ControlPlane.Billing;

public sealed class BillingCalendarTests
{
    private static readonly BillingRange March = new(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31));

    [Fact]
    public void ABillingDayStartsAtMidnightInNairobi()
    {
        Assert.Equal(new DateOnly(2026, 2, 28), BillingCalendar.DayOf(new DateTimeOffset(2026, 2, 28, 20, 59, 59, TimeSpan.Zero)));
        Assert.Equal(new DateOnly(2026, 3, 1), BillingCalendar.DayOf(new DateTimeOffset(2026, 2, 28, 21, 0, 0, TimeSpan.Zero)));
        Assert.Equal(new DateTimeOffset(2026, 2, 28, 21, 0, 0, TimeSpan.Zero), BillingCalendar.StartOf(March.Start));
    }

    [Fact]
    public void MonthsFollowTheCalendarFromTheFirstPlan()
    {
        Assert.Equal(
            [new BillingRange(new DateOnly(2027, 12, 1), new DateOnly(2027, 12, 31)), new BillingRange(new DateOnly(2028, 1, 1), new DateOnly(2028, 1, 31)), new BillingRange(new DateOnly(2028, 2, 1), new DateOnly(2028, 2, 29))],
            BillingCalendar.PeriodsUntil(BillingPeriodKind.Month, new DateOnly(2027, 12, 15), new DateOnly(2028, 2, 1)));
    }

    [Fact]
    public void AYearStartsInTheMonthTheClientJoined()
    {
        Assert.Equal([new BillingRange(new DateOnly(2026, 9, 1), new DateOnly(2027, 8, 31))],
            BillingCalendar.PeriodsUntil(BillingPeriodKind.Year, new DateOnly(2026, 9, 20), new DateOnly(2027, 8, 31)));
    }

    [Fact]
    public void TermsAndFuturePlansOpenNothing()
    {
        Assert.Empty(BillingCalendar.PeriodsUntil(BillingPeriodKind.Term, March.Start, March.End));
        Assert.Empty(BillingCalendar.PeriodsUntil(BillingPeriodKind.Month, new DateOnly(2026, 4, 2), March.End));
    }

    [Fact]
    public void ThePlanInForceOnTheFirstDayPricesTheWholePeriod()
    {
        var first = Plan(new DateOnly(2026, 2, 10), 1);
        var later = Plan(new DateOnly(2026, 3, 10), 2);

        Assert.Same(first, AccountPlan.For([later, first], March));
        Assert.Same(later, AccountPlan.For([later, first], new BillingRange(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30))));
        Assert.Same(later, AccountPlan.For([later], March));
        Assert.Null(AccountPlan.For([Plan(new DateOnly(2026, 4, 1), 1)], March));
    }

    [Fact]
    public void TheNewestPlanWinsWhenTwoStartOnOneDay()
    {
        var wrong = Plan(March.Start, 1);
        var right = Plan(March.Start, 2);

        Assert.Same(right, AccountPlan.For([right, wrong], March));
        Assert.Same(right, AccountPlan.For([right, wrong], new BillingRange(new DateOnly(2026, 2, 1), March.End)));
    }

    [Fact]
    public void ExchangeRatesUseTheLatestOnOrBeforeTheDayInEitherDirection()
    {
        var table = new ExchangeRateTable([Rate(100m, new DateOnly(2026, 3, 1), 1), Rate(125m, new DateOnly(2026, 3, 1), 2), Rate(200m, new DateOnly(2026, 4, 1), 3)]);

        Assert.Equal(1_250m, table.Convert(10m, "USD", "KES", March.End));
        Assert.Equal(10m, table.Convert(1_250m, "KES", "USD", March.End));
        Assert.Equal(10m, table.Convert(10m, "KES", "KES", DateOnly.MinValue));
        Assert.Null(table.Convert(10m, "USD", "KES", new DateOnly(2026, 2, 28)));
    }

    [Fact]
    public void OnlyTheNewestMonthlyFigureCounts()
    {
        var old = Cost("Hosting", 1);
        var current = Cost("hosting", 2);
        var other = Cost("Email", 1);

        Assert.Equal([current, other], MonthlyCost.Current([old, current, other]).OrderByDescending(cost => cost.CreatedAt));
    }

    private static AccountPlan Plan(DateOnly start, int minute)
    {
        return new AccountPlan { BillingAccountId = Guid.NewGuid(), PricePlanVersionId = Guid.NewGuid(), StartsOn = start, CreatedAt = At(minute), CreatedBy = "test" };
    }

    private static ExchangeRate Rate(decimal rate, DateOnly day, int minute)
    {
        return new ExchangeRate { FromCurrency = "USD", ToCurrency = "KES", Rate = rate, AsOf = day, Source = "test", CreatedAt = At(minute), CreatedBy = "test" };
    }

    private static MonthlyCost Cost(string name, int minute)
    {
        return new MonthlyCost { Month = March.End, Kind = MonthlyCostKind.Shared, Name = name, Currency = "USD", CreatedAt = At(minute), CreatedBy = "test" };
    }

    private static DateTimeOffset At(int minute)
    {
        return new DateTimeOffset(2026, 1, 1, 0, minute, 0, TimeSpan.Zero);
    }
}

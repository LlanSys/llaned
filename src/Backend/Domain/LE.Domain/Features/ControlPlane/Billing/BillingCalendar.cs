using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing;

/// <summary>Billing days are days in Nairobi, whatever time zone a workspace displays.</summary>
public static class BillingCalendar
{
    public const string TimeZoneId = "Africa/Nairobi";

    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    public static DateOnly DayOf(DateTimeOffset instant)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Zone).DateTime);
    }

    /// <summary>The first instant of a billing day, in UTC.</summary>
    public static DateTimeOffset StartOf(DateOnly day)
    {
        var local = day.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(local, Zone.GetUtcOffset(local)).ToUniversalTime();
    }

    public static BillingRange MonthOf(DateOnly day)
    {
        var start = new DateOnly(day.Year, day.Month, 1);
        return new BillingRange(start, start.AddMonths(1).AddDays(-1));
    }

    /// <summary>Every calendar month that a range touches.</summary>
    public static IEnumerable<BillingRange> MonthsIn(BillingRange range)
    {
        for (var month = MonthOf(range.Start); month.Start <= range.End; month = MonthOf(month.End.AddDays(1)))
        {
            yield return month;
        }
    }

    /// <summary>
    /// The periods from a client's first plan day until today. A month is a calendar month, and a year is twelve of them
    /// from the month the client joined. Terms have no pattern, so staff enter them and this returns none.
    /// </summary>
    public static IEnumerable<BillingRange> PeriodsUntil(BillingPeriodKind kind, DateOnly firstDay, DateOnly today)
    {
        var months = kind switch
        {
            BillingPeriodKind.Month => 1,
            BillingPeriodKind.Year => 12,
            BillingPeriodKind.Term => 0,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unsupported billing period.")
        };

        if (months == 0)
        {
            yield break;
        }

        for (var start = MonthOf(firstDay).Start; start <= today; start = start.AddMonths(months))
        {
            yield return new BillingRange(start, start.AddMonths(months).AddDays(-1));
        }
    }
}

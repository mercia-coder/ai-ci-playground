namespace Giving;

/// <summary>
/// How often a recurring gift is charged.
/// </summary>
public enum GivingFrequency
{
    /// <summary>Every 7 days.</summary>
    Weekly,

    /// <summary>Every 14 days.</summary>
    Fortnightly,

    /// <summary>Once a month, on the same day of the month where possible.</summary>
    Monthly,
}

/// <summary>
/// Works out the charge dates for recurring gifts.
/// </summary>
public static class RecurringSchedule
{
    /// <summary>
    /// Returns the next <paramref name="count"/> charge dates for a recurring gift.
    /// The first charge is on <paramref name="chargeStartDate"/> itself.
    /// </summary>
    /// <remarks>
    /// Monthly dates are always calculated from the start date (not from the
    /// previous charge), so a gift starting on the 31st falls back to the last day
    /// of shorter months (30th, or 28th/29th in February) and returns to the 31st
    /// in months that have one.
    /// </remarks>
    /// <param name="chargeStartDate">The date of the first charge.</param>
    /// <param name="frequency">How often the gift is charged.</param>
    /// <param name="count">How many charge dates to return. Zero returns an empty list.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="count"/> is negative, <paramref name="frequency"/> is not a
    /// known value, or the schedule would run past <see cref="DateOnly.MaxValue"/>.
    /// </exception>
    public static IReadOnlyList<DateOnly> NextChargeDates(
        DateOnly chargeStartDate, GivingFrequency frequency, int count)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(count), count, "Count must be zero or greater.");
        }

        if (!Enum.IsDefined(frequency))
        {
            throw new ArgumentOutOfRangeException(
                nameof(frequency), frequency, "Unknown giving frequency.");
        }

        var dates = new List<DateOnly>(count);
        for (int i = 0; i < count; i++)
        {
            dates.Add(frequency switch
            {
                GivingFrequency.Weekly => AddDays(chargeStartDate, 7L * i),
                GivingFrequency.Fortnightly => AddDays(chargeStartDate, 14L * i),
                // DateOnly.AddMonths clamps to the last day of shorter months.
                // Offsetting from the start date each time lets the day return to
                // the 31st instead of drifting down to 28/30.
                GivingFrequency.Monthly => chargeStartDate.AddMonths(i),
                _ => throw new InvalidOperationException("Unreachable."),
            });
        }

        return dates;
    }

    private static DateOnly AddDays(DateOnly date, long days)
    {
        if (days > DateOnly.MaxValue.DayNumber - date.DayNumber)
        {
            throw new ArgumentOutOfRangeException(
                nameof(days), "The schedule runs past the latest supported date.");
        }

        return date.AddDays((int)days);
    }
}

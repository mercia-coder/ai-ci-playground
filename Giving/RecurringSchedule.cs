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
    /// Returns the first <paramref name="count"/> charge dates for a recurring gift,
    /// counting from <paramref name="chargeStartDate"/>.
    /// The first charge is on <paramref name="chargeStartDate"/> itself, even if that date is in the past.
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

        // Check that the last charge fits before DateOnly.MaxValue *before*
        // allocating the list. Otherwise a huge count (e.g. int.MaxValue) would
        // try to reserve gigabytes and fail with OutOfMemoryException instead of
        // the documented ArgumentOutOfRangeException.
        if (count > 0 && !LastChargeFits(chargeStartDate, frequency, count - 1L))
        {
            throw new ArgumentOutOfRangeException(
                nameof(count), count, "The schedule runs past the latest supported date.");
        }

        var dates = new List<DateOnly>(count);
        for (int i = 0; i < count; i++)
        {
            dates.Add(frequency switch
            {
                // Safe to cast: LastChargeFits has checked the largest offset.
                GivingFrequency.Weekly => chargeStartDate.AddDays((int)(7L * i)),
                GivingFrequency.Fortnightly => chargeStartDate.AddDays((int)(14L * i)),
                // DateOnly.AddMonths clamps to the last day of shorter months.
                // Offsetting from the start date each time lets the day return to
                // the 31st instead of drifting down to 28/30.
                GivingFrequency.Monthly => chargeStartDate.AddMonths(i),
                _ => throw new InvalidOperationException("Unreachable."),
            });
        }

        return dates;
    }

    /// <summary>
    /// Whether the charge <paramref name="lastIndex"/> steps after the start date
    /// is on or before <see cref="DateOnly.MaxValue"/>.
    /// </summary>
    private static bool LastChargeFits(DateOnly start, GivingFrequency frequency, long lastIndex)
    {
        if (frequency == GivingFrequency.Monthly)
        {
            long monthsLeft = (DateOnly.MaxValue.Year - start.Year) * 12L
                + (DateOnly.MaxValue.Month - start.Month);
            return lastIndex <= monthsLeft;
        }

        long step = frequency == GivingFrequency.Weekly ? 7L : 14L;
        return step * lastIndex <= DateOnly.MaxValue.DayNumber - start.DayNumber;
    }
}

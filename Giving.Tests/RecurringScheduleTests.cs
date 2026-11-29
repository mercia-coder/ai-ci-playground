namespace Giving.Tests;

public class RecurringScheduleTests
{
    private static DateOnly D(int year, int month, int day) => new(year, month, day);

    [Fact]
    public void Weekly_EverySevenDays_StartingOnStartDate()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2026, 12, 28), GivingFrequency.Weekly, 3);

        Assert.Equal([D(2026, 12, 28), D(2027, 1, 4), D(2027, 1, 11)], dates);
    }

    [Fact]
    public void Fortnightly_EveryFourteenDays()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2026, 1, 1), GivingFrequency.Fortnightly, 4);

        Assert.Equal([D(2026, 1, 1), D(2026, 1, 15), D(2026, 1, 29), D(2026, 2, 12)], dates);
    }

    [Fact]
    public void Weekly_CrossesLeapDay_CountsThe29th()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2028, 2, 26), GivingFrequency.Weekly, 2);

        // 26 Feb + 7 days = 4 Mar, because 2028 has a 29 February.
        Assert.Equal([D(2028, 2, 26), D(2028, 3, 4)], dates);
    }

    [Fact]
    public void Fortnightly_CrossesLeapDay_CountsThe29th()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2028, 2, 20), GivingFrequency.Fortnightly, 2);

        // 20 Feb + 14 days = 5 Mar, because 2028 has a 29 February.
        Assert.Equal([D(2028, 2, 20), D(2028, 3, 5)], dates);
    }

    [Fact]
    public void Fortnightly_CrossesYearEnd()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2026, 12, 24), GivingFrequency.Fortnightly, 3);

        Assert.Equal([D(2026, 12, 24), D(2027, 1, 7), D(2027, 1, 21)], dates);
    }

    [Fact]
    public void Monthly_SameDayOfMonth()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2026, 1, 15), GivingFrequency.Monthly, 3);

        Assert.Equal([D(2026, 1, 15), D(2026, 2, 15), D(2026, 3, 15)], dates);
    }

    [Fact]
    public void Monthly_Starting31January_FallsBackAndReturnsTo31st()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2026, 1, 31), GivingFrequency.Monthly, 6);

        Assert.Equal(
            [
                D(2026, 1, 31),
                D(2026, 2, 28), // February (non-leap year) -> last day
                D(2026, 3, 31), // back to the 31st
                D(2026, 4, 30), // 30-day month -> last day
                D(2026, 5, 31),
                D(2026, 6, 30),
            ],
            dates);
    }

    [Fact]
    public void Monthly_Starting31January_LeapYear_FallsBackTo29February()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2028, 1, 31), GivingFrequency.Monthly, 3);

        Assert.Equal([D(2028, 1, 31), D(2028, 2, 29), D(2028, 3, 31)], dates);
    }

    [Fact]
    public void Monthly_Starting30th_ReturnsTo30thAfterFebruary()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2026, 1, 30), GivingFrequency.Monthly, 3);

        Assert.Equal([D(2026, 1, 30), D(2026, 2, 28), D(2026, 3, 30)], dates);
    }

    [Fact]
    public void Monthly_Starting29February_UsesLastDayInNonLeapYears()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2028, 2, 29), GivingFrequency.Monthly, 13);

        Assert.Equal(
            [
                D(2028, 2, 29),
                D(2028, 3, 29),
                D(2028, 4, 29),
                D(2028, 5, 29),
                D(2028, 6, 29),
                D(2028, 7, 29),
                D(2028, 8, 29),
                D(2028, 9, 29),
                D(2028, 10, 29),
                D(2028, 11, 29),
                D(2028, 12, 29),
                D(2029, 1, 29),
                D(2029, 2, 28), // non-leap year -> last day of February
            ],
            dates);
    }

    [Fact]
    public void Monthly_CrossesYearEnd()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2026, 11, 30), GivingFrequency.Monthly, 3);

        Assert.Equal([D(2026, 11, 30), D(2026, 12, 30), D(2027, 1, 30)], dates);
    }

    [Theory]
    [InlineData(GivingFrequency.Weekly)]
    [InlineData(GivingFrequency.Fortnightly)]
    [InlineData(GivingFrequency.Monthly)]
    public void ZeroCount_ReturnsEmpty(GivingFrequency frequency)
    {
        Assert.Empty(RecurringSchedule.NextChargeDates(D(2026, 1, 31), frequency, 0));
    }

    [Theory]
    [InlineData(GivingFrequency.Weekly)]
    [InlineData(GivingFrequency.Fortnightly)]
    [InlineData(GivingFrequency.Monthly)]
    public void CountOfOne_ReturnsOnlyStartDate(GivingFrequency frequency)
    {
        Assert.Equal([D(2026, 1, 31)], RecurringSchedule.NextChargeDates(D(2026, 1, 31), frequency, 1));
    }

    [Theory]
    [InlineData(2026, 3, 17, GivingFrequency.Weekly, 2026, 3, 24)]
    [InlineData(2026, 3, 17, GivingFrequency.Fortnightly, 2026, 3, 31)]
    [InlineData(2026, 3, 17, GivingFrequency.Monthly, 2026, 4, 17)]
    public void DonorChosenStartDate_IsFirstCharge_NextIsStartPlusFrequency(
        int y, int m, int d, GivingFrequency frequency, int ny, int nm, int nd)
    {
        var dates = RecurringSchedule.NextChargeDates(D(y, m, d), frequency, 2);

        Assert.Equal([D(y, m, d), D(ny, nm, nd)], dates);
    }

    [Fact]
    public void NegativeCount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RecurringSchedule.NextChargeDates(D(2026, 1, 1), GivingFrequency.Weekly, -1));
    }

    [Fact]
    public void UnknownFrequency_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RecurringSchedule.NextChargeDates(D(2026, 1, 1), (GivingFrequency)99, 1));
    }

    [Fact]
    public void LargeCount_Monthly_StaysOnDayAndDoesNotDrift()
    {
        // 100 years of monthly gifts from 31 January.
        var dates = RecurringSchedule.NextChargeDates(D(2026, 1, 31), GivingFrequency.Monthly, 1200);

        Assert.Equal(1200, dates.Count);
        Assert.Equal(D(2125, 12, 31), dates[^1]);
        Assert.All(dates, d => Assert.Equal(Math.Min(31, DateTime.DaysInMonth(d.Year, d.Month)), d.Day));
    }

    [Fact]
    public void LargeCount_Weekly_LastDateIsCorrect()
    {
        var dates = RecurringSchedule.NextChargeDates(D(2026, 1, 1), GivingFrequency.Weekly, 5200);

        Assert.Equal(D(2026, 1, 1).AddDays(7 * 5199), dates[^1]);
    }

    [Theory]
    [InlineData(GivingFrequency.Weekly)]
    [InlineData(GivingFrequency.Fortnightly)]
    [InlineData(GivingFrequency.Monthly)]
    public void ScheduleRunningPastMaxDate_Throws(GivingFrequency frequency)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(
            () => RecurringSchedule.NextChargeDates(D(9999, 12, 20), frequency, 3));

        Assert.Equal("count", ex.ParamName);
    }

    [Theory]
    [InlineData(GivingFrequency.Weekly)]
    [InlineData(GivingFrequency.Fortnightly)]
    [InlineData(GivingFrequency.Monthly)]
    public void IntMaxValueCount_ThrowsArgumentOutOfRange_WithoutAllocating(GivingFrequency frequency)
    {
        // Must throw before reserving room for int.MaxValue items,
        // so no OutOfMemoryException.
        var ex = Assert.Throws<ArgumentOutOfRangeException>(
            () => RecurringSchedule.NextChargeDates(D(2026, 1, 1), frequency, int.MaxValue));

        Assert.Equal("count", ex.ParamName);
    }

    [Fact]
    public void Monthly_LastChargeOnMaxMonth_IsAllowed()
    {
        var dates = RecurringSchedule.NextChargeDates(D(9999, 10, 31), GivingFrequency.Monthly, 3);

        Assert.Equal([D(9999, 10, 31), D(9999, 11, 30), D(9999, 12, 31)], dates);
    }

    [Fact]
    public void Weekly_LastChargeOnMaxDate_IsAllowed()
    {
        var dates = RecurringSchedule.NextChargeDates(D(9999, 12, 17), GivingFrequency.Weekly, 3);

        Assert.Equal([D(9999, 12, 17), D(9999, 12, 24), D(9999, 12, 31)], dates);
    }
}

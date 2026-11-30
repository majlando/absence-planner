using Business;

namespace UnitTests;

public class HolidayPeriodsTests
{
    [Fact]
    public void Weeks1To5_earned_in_October_expire_31_December_next_year()
    {
        var start = HolidayPeriods.Weeks1To5Start(new DateOnly(2025, 10, 15));

        Assert.Equal(new DateOnly(2025, 9, 1), start);
        Assert.Equal(new DateOnly(2026, 12, 31), HolidayPeriods.Weeks1To5Expires(start));
    }

    [Fact]
    public void Weeks1To5_earned_in_August_belong_to_the_period_that_started_last_September()
    {
        Assert.Equal(new DateOnly(2025, 9, 1), HolidayPeriods.Weeks1To5Start(new DateOnly(2026, 8, 31)));
    }

    [Fact]
    public void Week6_earned_in_2025_can_be_used_from_1_May_2026_to_30_April_2027()
    {
        var start = HolidayPeriods.Week6Start(new DateOnly(2025, 6, 1));

        Assert.Equal(new DateOnly(2025, 1, 1), start);
        Assert.Equal(new DateOnly(2026, 5, 1), HolidayPeriods.Week6UsableFrom(start));
        Assert.Equal(new DateOnly(2027, 4, 30), HolidayPeriods.Week6Expires(start));
    }
}

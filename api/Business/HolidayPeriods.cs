namespace Business;

// When holiday is earned and until when it can be used (docs/case.md).
// A period is named by its first day: 1 September for weeks 1–5, 1 January for week 6.
public static class HolidayPeriods
{
    // Weeks 1–5 are earned from 1 September to 31 August.
    public static DateOnly Weeks1To5Start(DateOnly date) =>
        new(date.Month >= 9 ? date.Year : date.Year - 1, 9, 1);

    // ... and can be used until 31 December the year after.
    public static DateOnly Weeks1To5Expires(DateOnly periodStart) => new(periodStart.Year + 1, 12, 31);

    // Week 6 is earned in the calendar year.
    public static DateOnly Week6Start(DateOnly date) => new(date.Year, 1, 1);

    // ... and can be used from 1 May the next year to 30 April the year after.
    public static DateOnly Week6UsableFrom(DateOnly periodStart) => new(periodStart.Year + 1, 5, 1);

    public static DateOnly Week6Expires(DateOnly periodStart) => new(periodStart.Year + 2, 4, 30);
}

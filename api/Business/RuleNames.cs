namespace Business;

// A rule in plain words, for the Rules page. Unit is e.g. "days" or "months".
public record RuleText(string Label, string Unit, string Explanation);

// The names of the rules in the rules table, and what they mean.
public static class RuleNames
{
    public const string DaysEarnedPerMonth = "DaysEarnedPerMonth";
    public const string Week6HoursEarnedPerMonth = "Week6HoursEarnedPerMonth";
    public const string MainHolidayDays = "MainHolidayDays";
    public const string NoticeMonthsMainHoliday = "NoticeMonthsMainHoliday";
    public const string NoticeMonthsOtherHoliday = "NoticeMonthsOtherHoliday";

    public static readonly Dictionary<string, RuleText> Texts = new()
    {
        [DaysEarnedPerMonth] = new("Holiday earned per month (weeks 1–5)", "days",
            "Each month an employee earns this many days. A day is a fifth of their work week."),
        [Week6HoursEarnedPerMonth] = new("Holiday earned per month (week 6)", "hours",
            "Each month a full-time employee (37 hours a week) earns this many hours. Part time earns its share."),
        [MainHolidayDays] = new("Summer holiday", "days",
            "A request with this many working days or more from 1 May to 30 September is summer holiday."),
        [NoticeMonthsMainHoliday] = new("Notice for summer holiday", "months",
            "Summer holiday should be requested this many months ahead. Otherwise the employee gets a warning."),
        [NoticeMonthsOtherHoliday] = new("Notice for other holiday", "months",
            "Other holiday should be requested this many months ahead. Otherwise the employee gets a warning."),
    };
}

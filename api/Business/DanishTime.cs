namespace Business;

// The company is in Denmark, so "today" is the date in Denmark.
// The server may use another time zone: the Docker container uses UTC.
public static class DanishTime
{
    private static readonly TimeZoneInfo Denmark = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

    public static DateOnly Today(this TimeProvider clock) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Denmark).DateTime);
}

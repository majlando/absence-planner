using Business;

namespace UnitTests;

public class DanishTimeTests
{
    private class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    // Denmark is UTC+2 in summer and UTC+1 in winter.
    [Theory]
    [InlineData("2026-06-14T21:59:00Z", "2026-06-14")]
    [InlineData("2026-06-14T22:00:00Z", "2026-06-15")]
    [InlineData("2026-01-14T23:00:00Z", "2026-01-15")]
    public void Today_is_the_date_in_Denmark(string utc, string expected)
    {
        var clock = new FixedClock(DateTimeOffset.Parse(utc));

        Assert.Equal(DateOnly.Parse(expected), clock.Today());
    }
}

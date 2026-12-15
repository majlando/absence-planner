using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests;

// Adding and removing company days off.
public class CalendarTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Admin_can_add_and_remove_a_company_day()
    {
        // Arrange
        var admin = await factory.LoginAsAdminAsync();

        // Act
        var added = await admin.PostAsJsonAsync("/api/calendar/company-days",
            new CompanyDayRequest(new DateOnly(2026, 12, 24), "Christmas Eve"));
        var days = await admin.GetFromJsonAsync<List<DayOffResponse>>("/api/calendar/2026");
        var id = days!.Single(d => d.Date == new DateOnly(2026, 12, 24)).CompanyDayId;
        var removed = await admin.DeleteAsync($"/api/calendar/company-days/{id}");
        var after = await admin.GetFromJsonAsync<List<DayOffResponse>>("/api/calendar/2026");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, added.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.DoesNotContain(after!, d => d.Date == new DateOnly(2026, 12, 24));
    }
}

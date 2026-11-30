using Business;
using Data;

namespace IntegrationTests;

public class HolidayEntryTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Saves_and_reads_holiday_entries()
    {
        factory.NewClient(); // starts the API, which runs the migrations and creates the admin
        using var db = new AppDataConnection(factory.ConnectionString);
        var adminId = (await new UserRepository(db).GetByEmailAsync(ApiFactory.AdminEmail))!.Id;
        await new EmployeeRepository(db).AddAsync(new Employee { UserId = adminId, Name = "Admin", StartDate = new DateOnly(2025, 1, 1) });
        var entries = new HolidayEntryRepository(db);

        await entries.AddAsync(new HolidayEntry
        {
            Id = Guid.NewGuid(),
            UserId = adminId,
            Account = HolidayAccounts.Weeks1To5,
            PeriodStart = new DateOnly(2025, 9, 1),
            Date = new DateOnly(2025, 9, 30),
            Type = EntryTypes.Earned,
            Hours = 15.392m,
        });

        var saved = Assert.Single(await entries.GetAsync(adminId));
        Assert.Equal(HolidayAccounts.Weeks1To5, saved.Account);
        Assert.Equal(15.392m, saved.Hours);
    }
}

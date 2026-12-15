using Data;

namespace Business;

// Public holidays and company days off.
// The methods that change data return an error message, or null when everything went well.
public class CalendarService(ICompanyDayRepository companyDays)
{
    // The years the system works with. Any other year is treated as a typo.
    public const int FirstYear = 2000;
    public const int LastYear = 2100;
    public const string YearError = "The year must be from 2000 to 2100";

    // All days off in a year: public holidays and company days off.
    public async Task<List<DayOff>> GetDaysOffAsync(int year)
    {
        var company = (await companyDays.GetForYearAsync(year)).Select(d => new DayOff(d.Date, d.Name, d.Id));
        return PublicHolidays.For(year).Concat(company).OrderBy(d => d.Date).ToList();
    }

    public async Task<string?> AddCompanyDayAsync(DateOnly date, string name)
    {
        if (PublicHolidays.For(date.Year).Any(d => d.Date == date))
            return "The day is already a public holiday";

        if (await companyDays.GetByDateAsync(date) is not null)
            return "The day is already a company day off";

        await companyDays.AddAsync(new CompanyDay { Id = Guid.NewGuid(), Date = date, Name = name });
        return null;
    }

    // Returns false if there is no company day with this id.
    public Task<bool> RemoveCompanyDayAsync(Guid id) => companyDays.DeleteAsync(id);
}

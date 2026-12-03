using Data;

namespace Business;

// One employee's holiday liability in DKK, added up per account.
public record EmployeeLiability(Employee Employee, decimal Weeks1To5, decimal Supplement, decimal Week6)
{
    public decimal Total => Weeks1To5 + Supplement + Week6;
}

// The holiday liability for everyone, using the balances that haven't expired.
public class LiabilityService(BalanceService balances, IEmployeeRepository employees, IRuleRepository rules)
{
    public async Task<List<EmployeeLiability>> GetAllAsync(DateOnly today)
    {
        var allRules = await rules.GetAllAsync();
        var result = new List<EmployeeLiability>();

        foreach (var e in await balances.GetAllAsync(today))
        {
            var salaries = await employees.GetSalariesAsync(e.Employee.UserId);
            var liabilities = e.Balances
                .Select(b => LiabilityCalculator.ForBalance(b, e.Employee, salaries, allRules, today))
                .ToList();

            result.Add(new EmployeeLiability(
                e.Employee,
                liabilities.Where(l => l.Account == HolidayAccounts.Weeks1To5).Sum(l => l.HolidayPay),
                liabilities.Sum(l => l.Supplement),
                liabilities.Where(l => l.Account == HolidayAccounts.Week6).Sum(l => l.HolidayPay)));
        }

        return result;
    }
}

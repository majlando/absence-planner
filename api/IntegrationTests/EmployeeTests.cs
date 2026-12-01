using System.Net;
using System.Net.Http.Json;
using Business;

namespace IntegrationTests;

public class EmployeeTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly DateOnly Start = new(2025, 3, 1);

    [Fact]
    public async Task Accounting_registers_an_employee_with_schedule_and_salary()
    {
        var accounting = await CreateUserAsync("acc1@example.com", Roles.Accounting);
        var id = await IdOfAsync("emp1@example.com", Roles.Employee);

        var saved = await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Anna Jensen", Start, null));
        var schedule = await accounting.PostAsJsonAsync($"/api/employees/{id}/schedules",
            new ScheduleRequest(new DateOnly(2026, 1, 1), 7.5m, 7.5m, 7.5m, 7.5m, 0, 0, 0));
        var salary = await accounting.PostAsJsonAsync($"/api/employees/{id}/salaries", new SalaryRequest(Start, 40000));
        var employee = await accounting.GetFromJsonAsync<EmployeeDetailsResponse>($"/api/employees/{id}");

        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, schedule.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, salary.StatusCode);
        Assert.Equal("Anna Jensen", employee!.Name);
        Assert.Equal(2, employee.Schedules.Count); // the default one and the new one
        var standard = employee.Schedules[0];
        Assert.Equal(37m, standard.Monday + standard.Tuesday + standard.Wednesday + standard.Thursday + standard.Friday);
        Assert.Equal(40000, Assert.Single(employee.Salaries).Monthly);
    }

    [Fact]
    public async Task Saving_again_changes_the_details_but_keeps_one_default_schedule()
    {
        var accounting = await CreateUserAsync("acc10@example.com", Roles.Accounting);
        var id = await IdOfAsync("emp10@example.com", Roles.Employee);

        await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Anna Jensen", Start, null));
        var saved = await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Anna Holm", Start, new DateOnly(2026, 6, 30)));
        var employee = await accounting.GetFromJsonAsync<EmployeeDetailsResponse>($"/api/employees/{id}");

        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        Assert.Equal("Anna Holm", employee!.Name);
        Assert.Single(employee.Schedules);
    }

    [Fact]
    public async Task Accounting_sees_everyone_also_users_without_employment()
    {
        var accounting = await CreateUserAsync("acc2@example.com", Roles.Accounting);

        var all = await accounting.GetFromJsonAsync<List<EmployeeResponse>>("/api/employees");

        Assert.Contains(all!, e => e.Email == ApiFactory.AdminEmail && e.Name == null);
    }

    [Fact]
    public async Task Admin_can_do_what_accounting_can()
    {
        var admin = await factory.LoginAsAdminAsync();
        var id = await IdOfAsync("emp9@example.com", Roles.Employee);

        var saved = await admin.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Dina", Start, null));
        var list = await admin.GetAsync("/api/employees");
        var employee = await admin.GetAsync($"/api/employees/{id}");

        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(HttpStatusCode.OK, employee.StatusCode);
    }

    [Fact]
    public async Task Employee_sees_themselves()
    {
        var accounting = await CreateUserAsync("acc3@example.com", Roles.Accounting);
        var employee = await CreateUserAsync("emp3@example.com", Roles.Employee);
        var id = await IdOfAsync("emp3@example.com", Roles.Employee);
        await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Bo Nielsen", Start, null));

        var response = await employee.GetAsync($"/api/employees/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Employee_cannot_see_someone_else()
    {
        var employee = await CreateUserAsync("emp4@example.com", Roles.Employee);
        var otherId = await IdOfAsync("emp5@example.com", Roles.Employee);

        var response = await employee.GetAsync($"/api/employees/{otherId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Employee_cannot_list_or_register_employees()
    {
        var employee = await CreateUserAsync("emp6@example.com", Roles.Employee);
        var id = await IdOfAsync("emp6@example.com", Roles.Employee);

        var list = await employee.GetAsync("/api/employees");
        var save = await employee.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Me", Start, null));

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, save.StatusCode);
    }

    [Fact]
    public async Task User_without_employment_gives_404()
    {
        var employee = await CreateUserAsync("emp7@example.com", Roles.Employee);
        var id = await IdOfAsync("emp7@example.com", Roles.Employee);

        var response = await employee.GetAsync($"/api/employees/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_schedule_and_salary_give_400()
    {
        var accounting = await CreateUserAsync("acc8@example.com", Roles.Accounting);
        var id = await IdOfAsync("emp8@example.com", Roles.Employee);
        await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Cai", Start, null));

        var schedule = await accounting.PostAsJsonAsync($"/api/employees/{id}/schedules",
            new ScheduleRequest(new DateOnly(2026, 1, 1), 25, 0, 0, 0, 0, 0, 0));
        var salary = await accounting.PostAsJsonAsync($"/api/employees/{id}/salaries", new SalaryRequest(Start, 0));

        Assert.Equal(HttpStatusCode.BadRequest, schedule.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, salary.StatusCode);
    }

    [Fact]
    public async Task Breaking_the_employment_rules_gives_400()
    {
        var accounting = await CreateUserAsync("acc11@example.com", Roles.Accounting);
        var id = await IdOfAsync("emp11@example.com", Roles.Employee);

        var unknownUser = await accounting.PutAsJsonAsync($"/api/employees/{Guid.NewGuid()}", new EmployeeRequest("Nobody", Start, null));
        var endBeforeStart = await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Eva", Start, Start.AddDays(-1)));
        var salaryWithoutEmployment = await accounting.PostAsJsonAsync($"/api/employees/{id}/salaries", new SalaryRequest(Start, 40000));

        await accounting.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Eva", Start, null));
        await accounting.PostAsJsonAsync($"/api/employees/{id}/salaries", new SalaryRequest(Start, 40000));
        var sameSalaryDate = await accounting.PostAsJsonAsync($"/api/employees/{id}/salaries", new SalaryRequest(Start, 41000));
        // The default schedule starts on the start date.
        var sameScheduleDate = await accounting.PostAsJsonAsync($"/api/employees/{id}/schedules",
            new ScheduleRequest(Start, 7.5m, 0, 0, 0, 0, 0, 0));

        Assert.Equal(HttpStatusCode.BadRequest, unknownUser.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, endBeforeStart.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, salaryWithoutEmployment.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, sameSalaryDate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, sameScheduleDate.StatusCode);
    }

    // Creates a user with the password "secret123" and logs in as them.
    private async Task<HttpClient> CreateUserAsync(string email, string role)
    {
        await IdOfAsync(email, role);
        return await factory.LoginAsync(email, "secret123");
    }

    // Creates the user if needed and returns the id.
    private async Task<Guid> IdOfAsync(string email, string role)
    {
        var admin = await factory.LoginAsAdminAsync();
        await admin.PostAsJsonAsync("/api/users", new CreateUserRequest(email, "secret123", role));
        var users = await admin.GetFromJsonAsync<List<UserResponse>>("/api/users");
        return users!.Single(u => u.Email == email).Id;
    }
}

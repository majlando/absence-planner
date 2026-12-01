using System.Net;
using System.Net.Http.Json;
using Business;

namespace IntegrationTests;

public class UserManagementTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("not-an-email", "secret123", Roles.Employee)]
    [InlineData("anna@example.com", "short", Roles.Employee)]
    [InlineData("anna@example.com", "secret123", "Boss")]
    public async Task Invalid_user_gives_400(string email, string password, string role)
    {
        var admin = await factory.LoginAsAdminAsync();

        var response = await admin.PostAsJsonAsync("/api/users", new CreateUserRequest(email, password, role));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Email_in_use_gives_400()
    {
        var admin = await factory.LoginAsAdminAsync();
        await CreateUserAsync(admin, "twice@example.com");
        var otherId = await CreateUserAsync(admin, "other@example.com");

        var create = await admin.PostAsJsonAsync("/api/users", new CreateUserRequest("Twice@Example.com", "secret123", Roles.Employee));
        var update = await admin.PutAsJsonAsync($"/api/users/{otherId}", new UpdateUserRequest("twice@example.com", Roles.Employee, true));

        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
    }

    [Fact]
    public async Task New_user_can_log_in()
    {
        var admin = await factory.LoginAsAdminAsync();

        var response = await admin.PostAsJsonAsync("/api/users",
            new CreateUserRequest("New@Example.com", "secret123", Roles.Employee));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        // Emails are saved in lower case, so the case doesn't matter.
        await factory.LoginAsync(" new@example.com ", "secret123");
    }

    [Fact]
    public async Task Admin_cannot_deactivate_themselves_or_remove_their_admin_role()
    {
        var admin = await factory.LoginAsAdminAsync();
        var me = await admin.GetFromJsonAsync<MeResponse>("/api/auth/me");

        var deactivate = await admin.PutAsJsonAsync($"/api/users/{me!.Id}", new UpdateUserRequest(ApiFactory.AdminEmail, Roles.Admin, false));
        var demote = await admin.PutAsJsonAsync($"/api/users/{me.Id}", new UpdateUserRequest(ApiFactory.AdminEmail, Roles.Employee, true));

        Assert.Equal(HttpStatusCode.BadRequest, deactivate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, demote.StatusCode);
    }

    [Fact]
    public async Task Deactivated_user_cannot_log_in()
    {
        var admin = await factory.LoginAsAdminAsync();
        await admin.PostAsJsonAsync("/api/users", new CreateUserRequest("leaving@example.com", "secret123", Roles.Employee));
        var users = await admin.GetFromJsonAsync<List<UserResponse>>("/api/users");
        var id = users!.Single(u => u.Email == "leaving@example.com").Id;

        await admin.PutAsJsonAsync($"/api/users/{id}", new UpdateUserRequest("leaving@example.com", Roles.Employee, false));
        var response = await factory.NewClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest("leaving@example.com", "secret123"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Deactivated_user_is_logged_out()
    {
        var admin = await factory.LoginAsAdminAsync();
        var id = await CreateUserAsync(admin, "gone@example.com");
        var user = await factory.LoginAsync("gone@example.com", "secret123");

        await admin.PutAsJsonAsync($"/api/users/{id}", new UpdateUserRequest("gone@example.com", Roles.Employee, false));
        var response = await user.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task User_with_changed_role_is_logged_out()
    {
        var admin = await factory.LoginAsAdminAsync();
        var id = await CreateUserAsync(admin, "promoted@example.com");
        var user = await factory.LoginAsync("promoted@example.com", "secret123");

        await admin.PutAsJsonAsync($"/api/users/{id}", new UpdateUserRequest("promoted@example.com", Roles.Accounting, true));
        var response = await user.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Employee_cannot_create_users()
    {
        var admin = await factory.LoginAsAdminAsync();
        await admin.PostAsJsonAsync("/api/users", new CreateUserRequest("emp@example.com", "secret123", Roles.Employee));
        var employee = await factory.LoginAsync("emp@example.com", "secret123");

        var response = await employee.PostAsJsonAsync("/api/users",
            new CreateUserRequest("other@example.com", "secret123", Roles.Admin));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task User_can_change_own_password()
    {
        var admin = await factory.LoginAsAdminAsync();
        await admin.PostAsJsonAsync("/api/users", new CreateUserRequest("pw@example.com", "secret123", Roles.Employee));
        var user = await factory.LoginAsync("pw@example.com", "secret123");

        var wrong = await user.PostAsJsonAsync("/api/auth/password", new ChangePasswordRequest("wrong-old", "new-secret"));
        var right = await user.PostAsJsonAsync("/api/auth/password", new ChangePasswordRequest("secret123", "new-secret"));

        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, right.StatusCode);
        await factory.LoginAsync("pw@example.com", "new-secret");
    }

    // Creates an employee with the password "secret123" and returns the id.
    private static async Task<Guid> CreateUserAsync(HttpClient admin, string email)
    {
        await admin.PostAsJsonAsync("/api/users", new CreateUserRequest(email, "secret123", Roles.Employee));
        var users = await admin.GetFromJsonAsync<List<UserResponse>>("/api/users");
        return users!.Single(u => u.Email == email).Id;
    }
}

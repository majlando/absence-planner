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
        // Arrange
        var admin = await factory.LoginAsAdminAsync();

        // Act
        var response = await admin.PostAsJsonAsync("/api/users", new CreateUserRequest(email, password, role));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task User_with_changed_email_must_log_in_again()
    {
        // Arrange
        var admin = await factory.LoginAsAdminAsync();
        var id = await CreateUserAsync(admin, "old-email@example.com");
        var user = await factory.LoginAsync("old-email@example.com", "secret123");

        // Act
        await admin.PutAsJsonAsync($"/api/users/{id}", new UpdateUserRequest("new-email@example.com", Roles.Employee, true));
        var response = await user.GetAsync("/api/auth/me");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Deactivated_user_cannot_log_in()
    {
        // Arrange
        var admin = await factory.LoginAsAdminAsync();
        var id = await CreateUserAsync(admin, "leaving@example.com");

        // Act
        await admin.PutAsJsonAsync($"/api/users/{id}", new UpdateUserRequest("leaving@example.com", Roles.Employee, false));
        var response = await factory.NewClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest("leaving@example.com", "secret123"));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Creates an employee with the password "secret123" and returns the id.
    private static async Task<Guid> CreateUserAsync(HttpClient admin, string email)
    {
        await admin.PostAsJsonAsync("/api/users", new CreateUserRequest(email, "secret123", Roles.Employee));
        var users = await admin.GetFromJsonAsync<List<UserResponse>>("/api/users");
        return users!.Single(u => u.Email == email).Id;
    }
}

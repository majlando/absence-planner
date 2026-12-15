using System.Net;
using System.Net.Http.Json;
using Business;

namespace IntegrationTests;

// Login, the token and role-based access.
public class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Not_logged_in_gives_401()
    {
        // Act
        var response = await factory.NewClient().GetAsync("/api/auth/me");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_gives_401()
    {
        // Act
        var response = await factory.NewClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest(ApiFactory.AdminEmail, "wrong-password"));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_login()
    {
        // Arrange: a new user, so the other tests can still log in as the admin
        await factory.CreateUserAsync("locked@example.com");
        for (var i = 0; i < LoginLimit.MaxWrongPasswords; i++)
            await factory.NewClient().PostAsJsonAsync("/api/auth/login",
                new LoginRequest("locked@example.com", "wrong-password"));

        // Act: now even the right password is refused
        var response = await factory.NewClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest("locked@example.com", ApiFactory.Password));

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task Login_then_me_returns_the_user()
    {
        // Arrange
        var client = await factory.LoginAsAdminAsync();

        // Act
        var me = await client.GetFromJsonAsync<MeResponse>("/api/auth/me");

        // Assert
        Assert.Equal(ApiFactory.AdminEmail, me!.Email);
        Assert.Equal(Roles.Admin, me.Role);
    }

    [Fact]
    public async Task Wrong_role_gives_403()
    {
        // Arrange
        var client = await factory.LoginNewUserAsync("employee@example.com", Roles.Employee);

        // Act
        var response = await client.GetAsync("/api/users");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}

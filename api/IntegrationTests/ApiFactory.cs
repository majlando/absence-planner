using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Business;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace IntegrationTests;

// Starts the API with a fresh PostgreSQL database (in a Docker container via Testcontainers).
// Each test class gets its own factory, so tests don't share data.
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public const string AdminEmail = "admin@example.com";
    public const string AdminPassword = "admin-password";

    public string ConnectionString => _db.GetConnectionString();

    public Task InitializeAsync() => _db.StartAsync();

    public HttpClient NewClient() => CreateClient();

    // Logs in and returns a client that sends the token with every request.
    public async Task<HttpClient> LoginAsync(string email, string password)
    {
        var client = NewClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    public Task<HttpClient> LoginAsAdminAsync() => LoginAsync(AdminEmail, AdminPassword);

    // The password of every user the helpers below create.
    public const string Password = "secret123";

    // Creates a user, unless the email is already taken, and returns the id.
    public async Task<Guid> CreateUserAsync(string email, string role = Roles.Employee)
    {
        var admin = await LoginAsAdminAsync();
        await admin.PostAsJsonAsync("/api/users", new CreateUserRequest(email, Password, role));
        var users = await admin.GetFromJsonAsync<List<UserResponse>>("/api/users");
        return users!.Single(u => u.Email == email).Id;
    }

    // Creates a user and logs in as them.
    public async Task<HttpClient> LoginNewUserAsync(string email, string role)
    {
        await CreateUserAsync(email, role);
        return await LoginAsync(email, Password);
    }

    // Creates a user with employment details (name Anna, the default full-time schedule) and returns the id.
    public async Task<Guid> RegisterEmployeeAsync(string email, DateOnly start, DateOnly? end = null, string role = Roles.Employee)
    {
        var id = await CreateUserAsync(email, role);
        var admin = await LoginAsAdminAsync();
        await admin.PutAsJsonAsync($"/api/employees/{id}", new EmployeeRequest("Anna", start, end));
        return id;
    }

    // Like RegisterEmployeeAsync, and logs in as the employee.
    public async Task<(HttpClient Client, Guid Id)> LoginNewEmployeeAsync(string email, DateOnly start, string role = Roles.Employee)
    {
        var id = await RegisterEmployeeAsync(email, start, null, role);
        return (await LoginAsync(email, Password), id);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
        .UseSetting("ConnectionStrings:Default", ConnectionString)
        .UseSetting("ADMIN_EMAIL", AdminEmail)
        .UseSetting("ADMIN_PASSWORD", AdminPassword)
        .UseSetting("JWT_SECRET", "a-test-secret-that-is-at-least-32-characters");

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }
}

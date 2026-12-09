using Business;
using Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using NJsonSchema;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Missing connection string 'Default'");

builder.Services.AddBusiness(connectionString);
builder.Services.AddValidation();
// The clock. Tests can replace it to get a fixed date.
builder.Services.AddSingleton(TimeProvider.System);

// The keys that protect the login cookie. Saved in a folder (a Docker volume), so users stay logged in after a redeploy.
var keysPath = builder.Configuration["KEYS_PATH"];
if (!string.IsNullOrEmpty(keysPath))
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath));

// Login with a cookie. The API answers 401/403 instead of redirecting to a login page.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "auth";
        // The browser only sends the cookie from our own site.
        options.Cookie.SameSite = SameSiteMode.Strict;
        // The browser only sends the cookie over HTTPS (and to http://localhost when testing).
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Events.OnValidatePrincipal = AuthEndpoints.CheckUserAsync;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

// Every endpoint needs login, unless it says AllowAnonymous.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiDocument(doc =>
{
    doc.Title = "Absence Planner API";
    // Without this, the generated TypeScript client marks every field as optional (e.g. "name?: string").
    // Here every field that can't be null is marked as required.
    doc.PostProcess = d =>
    {
        foreach (var property in d.Components.Schemas.Values.SelectMany(s => s.Properties.Values))
            if (!property.IsNullable(SchemaType.OpenApi3))
                property.IsRequired = true;
    };
});

var app = builder.Build();

// Set up the database: run migrations, create the first admin and maybe add demo data.
// Tests can turn this off with the setting Migrate=false.
if (app.Configuration.GetValue("Migrate", true))
{
    await Migrator.RunAsync(connectionString);

    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<UserService>().CreateFirstAdminAsync(
        app.Configuration["ADMIN_EMAIL"] ?? throw new InvalidOperationException("Missing ADMIN_EMAIL"),
        app.Configuration["ADMIN_PASSWORD"] ?? throw new InvalidOperationException("Missing ADMIN_PASSWORD"));

    if (app.Configuration.GetValue("SEED_DEMO_DATA", false))
    {
        // Docker gives an empty string when DEMO_PASSWORD isn't in .env.
        var demoPassword = app.Configuration["DEMO_PASSWORD"];
        if (string.IsNullOrEmpty(demoPassword))
            throw new InvalidOperationException("Missing DEMO_PASSWORD");

        await scope.ServiceProvider.GetRequiredService<DemoData>().AddAsync(demoPassword);
    }
}

app.UseOpenApi();
app.UseSwaggerUi();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthEndpoints();
app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapRuleEndpoints();
app.MapCalendarEndpoints();
app.MapEmployeeEndpoints();
app.MapBalanceEndpoints();
app.MapRequestEndpoints();
app.MapLiabilityEndpoints();

app.Run();

// Lets the integration tests start the API.
public partial class Program;

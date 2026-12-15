using System.Text;
using Business;
using Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using NJsonSchema;
using NSwag;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Missing connection string 'Default'");

builder.Services.AddBusiness(connectionString);
// Checks the [Required], [Range] … attributes on the request records.
builder.Services.AddValidation();
// The clock. Tests can replace it to get a fixed date.
builder.Services.AddSingleton(TimeProvider.System);

// The secret that signs the login tokens (JWT). HS256 needs at least 32 characters.
var jwtSecret = builder.Configuration["JWT_SECRET"];
if (jwtSecret is null || jwtSecret.Length < 32)
    throw new InvalidOperationException("JWT_SECRET must be at least 32 characters");
var jwtKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
builder.Services.AddSingleton(new Tokens(jwtKey));

// Authentication: a JWT in the header "Authorization: Bearer <token>".
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            IssuerSigningKey = jwtKey,
            // Only this API makes and reads the tokens, so there is no issuer or audience to check.
            ValidateIssuer = false,
            ValidateAudience = false,
            // The token stops working exactly when it expires (after 8 hours).
            ClockSkew = TimeSpan.Zero,
        };
        options.Events = new JwtBearerEvents { OnTokenValidated = AuthEndpoints.CheckUserAsync };
    });

// Every endpoint requires login unless it is marked AllowAnonymous.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiDocument(doc =>
{
    doc.Title = "Absence Planner API";
    // Gives Swagger an Authorize button. Paste the token from /api/auth/login there.
    doc.AddSecurity("Bearer", [], new OpenApiSecurityScheme
    {
        Type = OpenApiSecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
    });
    // Without this, the generated TypeScript client marks every field as optional (e.g. "name?: string").
    // This marks every field that can't be null as required.
    doc.PostProcess = d =>
    {
        foreach (var property in d.Components.Schemas.Values.SelectMany(s => s.Properties.Values))
            if (!property.IsNullable(SchemaType.OpenApi3))
                property.IsRequired = true;
    };
});

var app = builder.Build();

// Set up the database: create the tables, the first admin and, if enabled, the demo data.
await Schema.CreateAsync(connectionString);

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<UserService>().CreateFirstAdminAsync(
        app.Configuration["ADMIN_EMAIL"] ?? throw new InvalidOperationException("Missing ADMIN_EMAIL"),
        app.Configuration["ADMIN_PASSWORD"] ?? throw new InvalidOperationException("Missing ADMIN_PASSWORD"));

    if (app.Configuration.GetValue("SEED_DEMO_DATA", false))
    {
        // Docker Compose passes an empty string when DEMO_PASSWORD isn't in .env.
        var demoPassword = app.Configuration["DEMO_PASSWORD"];
        if (string.IsNullOrEmpty(demoPassword))
            throw new InvalidOperationException("Missing DEMO_PASSWORD");

        await scope.ServiceProvider.GetRequiredService<DemoData>().AddAsync(demoPassword);
    }
}

// The API docs, at /swagger.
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
app.MapTransferEndpoints();

app.Run();

// Lets the integration tests start the API.
public partial class Program;

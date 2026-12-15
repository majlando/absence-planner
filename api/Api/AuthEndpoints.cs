using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Business;
using Microsoft.AspNetCore.Authentication.JwtBearer;

// Logging in, getting the current user (/me) and changing the password.
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth");

        // Checks email and password and returns a login token (JWT).
        // There is no logout endpoint: the client logs out by forgetting the token.
        auth.MapPost("/login", async (LoginRequest request, UserService users, Tokens tokens) =>
            {
                // After 5 wrong passwords in a row, the user must wait 15 minutes (LoginLimit).
                if (await users.IsLockedAsync(request.Email))
                    return Results.StatusCode(StatusCodes.Status429TooManyRequests);

                var user = await users.LoginAsync(request.Email, request.Password);
                if (user is null)
                    return Results.Unauthorized();

                return Results.Ok(new LoginResponse(tokens.Create(user)));
            })
            .AllowAnonymous()
            .Produces<LoginResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status429TooManyRequests);

        // Returns the logged-in user.
        auth.MapGet("/me", (ClaimsPrincipal user) =>
            {
                var email = user.FindFirstValue(ClaimTypes.Email)!;
                var role = user.FindFirstValue(ClaimTypes.Role)!;
                return new MeResponse(user.UserId(), email, role);
            })
            .Produces<MeResponse>();

        // Changes the logged-in user's own password.
        auth.MapPost("/password", async (ChangePasswordRequest request, UserService users, ClaimsPrincipal user) =>
            {
                var error = await users.ChangePasswordAsync(user.UserId(), request.OldPassword, request.NewPassword);
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem();
    }

    // The id of the logged-in user, saved in the token at login.
    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // Runs on every request with a token. Deactivated users, and users with a new role or email, must log in again.
    public static async Task CheckUserAsync(TokenValidatedContext context)
    {
        var me = context.Principal!;
        var users = context.HttpContext.RequestServices.GetRequiredService<UserService>();
        var user = await users.GetAsync(me.UserId());

        // The token still has the role and email from when the user logged in.
        var mustLogInAgain = user == null
            || !user.Active
            || user.Role != me.FindFirstValue(ClaimTypes.Role)
            || user.Email != me.FindFirstValue(ClaimTypes.Email);
        if (mustLogInAgain)
            context.Fail("Log in again");
    }
}

public record LoginRequest([Required] string Email, [Required] string Password);

public record LoginResponse(string Token);

public record ChangePasswordRequest([Required] string OldPassword, [Required, MinLength(8)] string NewPassword);

public record MeResponse(Guid Id, string Email, string Role);

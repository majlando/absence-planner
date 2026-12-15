using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Business;

// User management: creating, editing and listing logins. Admin only.
public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        // Only admins may use these endpoints.
        var users = app.MapGroup("/api/users").RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        users.MapGet("", async (UserService service) =>
                (await service.GetAllAsync()).Select(u => new UserResponse(u.Id, u.Email, u.Role, u.Active)))
            .Produces<IEnumerable<UserResponse>>();

        users.MapGet("/{id:guid}", async (Guid id, UserService service) =>
            {
                var user = await service.GetAsync(id);
                if (user == null)
                    return Results.NotFound();

                return Results.Ok(new UserResponse(user.Id, user.Email, user.Role, user.Active));
            })
            .Produces<UserResponse>()
            .Produces(StatusCodes.Status404NotFound);

        users.MapPost("", async (CreateUserRequest request, UserService service) =>
            {
                var error = await service.CreateAsync(request.Email, request.Password, request.Role);
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem();

        users.MapPut("/{id:guid}", async (Guid id, UpdateUserRequest request, UserService service, ClaimsPrincipal me) =>
            {
                var error = await service.UpdateAsync(me.UserId(), id, request.Email, request.Role, request.Active);
                if (error != null)
                    return Errors.BadRequest(error);

                return Results.NoContent();
            })
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem();
    }
}

public record UserResponse(Guid Id, string Email, string Role, bool Active);

public record CreateUserRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password,
    [Required, AllowedValues(Roles.Employee, Roles.Accounting, Roles.Admin)] string Role);

public record UpdateUserRequest(
    [Required, EmailAddress] string Email,
    [Required, AllowedValues(Roles.Employee, Roles.Accounting, Roles.Admin)] string Role,
    bool Active);

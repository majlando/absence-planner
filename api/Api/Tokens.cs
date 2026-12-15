using Data;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

// Makes the login tokens (JWT). They are signed with JWT_SECRET from .env.
public class Tokens(SymmetricSecurityKey key)
{
    public string Create(User user) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        // When a request comes in, these are read as ClaimTypes.NameIdentifier, Email and Role (see AuthEndpoints).
        Claims = new Dictionary<string, object>
        {
            ["sub"] = user.Id.ToString(),
            ["email"] = user.Email,
            ["role"] = user.Role,
        },
        // One working day, so nobody is logged out in the middle of the day.
        Expires = DateTime.UtcNow.AddHours(8),
        SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
    });
}

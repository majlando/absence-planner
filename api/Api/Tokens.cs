using Data;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

// Makes the login tokens (JWT). They are signed with JWT_SECRET from .env.
public class Tokens(SymmetricSecurityKey key)
{
    public string Create(User user) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Claims = new Dictionary<string, object>
        {
            ["sub"] = user.Id.ToString(),
            ["email"] = user.Email,
            ["role"] = user.Role,
        },
        // One work day, so nobody is sent to the login page in the middle of their work.
        Expires = DateTime.UtcNow.AddHours(8),
        SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
    });
}

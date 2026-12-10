using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace Business;

// Hashes passwords with Argon2id and a random salt. Saved as "argon2id$salt$hash".
public static class Passwords
{
    private const string Prefix = "argon2id$";

    // Checks the hashes made before Argon2id (ASP.NET Core's PasswordHasher, PBKDF2).
    private static readonly PasswordHasher<object> OldHasher = new();

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        return Prefix + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(Argon2(password, salt));
    }

    public static bool Verify(string hash, string password)
    {
        if (IsOld(hash))
            return OldHasher.VerifyHashedPassword(null!, hash, password) != PasswordVerificationResult.Failed;

        var parts = hash.Split('$');
        var salt = Convert.FromBase64String(parts[1]);
        var expected = Convert.FromBase64String(parts[2]);
        // Takes the same time no matter where the bytes differ, so it gives nothing away.
        return CryptographicOperations.FixedTimeEquals(Argon2(password, salt), expected);
    }

    // A hash from before Argon2id. It is replaced at the next login.
    public static bool IsOld(string hash) => !hash.StartsWith(Prefix);

    // OWASP's minimum settings for Argon2id: 19 MiB memory, 2 rounds, 1 thread.
    private static byte[] Argon2(string password, byte[] salt)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = 19456,
            Iterations = 2,
            DegreeOfParallelism = 1,
        };
        return argon2.GetBytes(32);
    }
}

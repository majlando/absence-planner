using Business;
using Microsoft.AspNetCore.Identity;

namespace UnitTests;

// Hashing and checking passwords, also hashes from before Argon2id.
public class PasswordsTests
{
    [Fact]
    public void Correct_password_works()
    {
        // Act
        var hash = Passwords.Hash("secret123");

        // Assert
        Assert.True(Passwords.Verify(hash, "secret123"));
    }

    [Fact]
    public void Wrong_password_does_not_work()
    {
        // Act
        var hash = Passwords.Hash("secret123");

        // Assert
        Assert.False(Passwords.Verify(hash, "wrong"));
    }

    [Fact]
    public void Old_hash_still_works()
    {
        // Arrange: a hash made before Argon2id
        var oldHash = new PasswordHasher<object>().HashPassword(null!, "secret123");

        // Act
        var works = Passwords.Verify(oldHash, "secret123");

        // Assert
        Assert.True(works);
        Assert.True(Passwords.IsOld(oldHash));
        Assert.False(Passwords.IsOld(Passwords.Hash("secret123")));
    }
}

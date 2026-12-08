using Business;

namespace UnitTests;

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
}

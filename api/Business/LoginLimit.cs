namespace Business;

// Stops password guessing: after 5 wrong passwords in a row, a user can't log in for 15 minutes.
// It is kept in memory, so restarting the API forgets it.
public class LoginLimit(TimeProvider clock)
{
    public const int MaxWrongPasswords = 5;
    public static readonly TimeSpan LockTime = TimeSpan.FromMinutes(15);

    // Per user: the number of wrong passwords in a row, and when the last one was.
    // Several logins can happen at once, so the dictionary is only used inside a lock.
    private readonly Dictionary<Guid, (int Count, DateTimeOffset Last)> _wrong = [];

    public bool IsLocked(Guid userId)
    {
        lock (_wrong)
            return _wrong.TryGetValue(userId, out var wrong)
                && wrong.Count >= MaxWrongPasswords
                && clock.GetUtcNow() < wrong.Last + LockTime;
    }

    public void WrongPassword(Guid userId)
    {
        lock (_wrong)
        {
            // Wrong passwords from longer ago than the lock time are forgotten.
            var count = _wrong.TryGetValue(userId, out var wrong) && clock.GetUtcNow() < wrong.Last + LockTime
                ? wrong.Count
                : 0;
            _wrong[userId] = (count + 1, clock.GetUtcNow());
        }
    }

    public void RightPassword(Guid userId)
    {
        lock (_wrong)
            _wrong.Remove(userId);
    }
}

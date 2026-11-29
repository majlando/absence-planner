using Data;

namespace UnitTests;

// Keeps users in a list instead of the database.
public class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Task<bool> AnyAsync() => Task.FromResult(Users.Count > 0);

    public Task AddAsync(User user)
    {
        Users.Add(user);
        return Task.CompletedTask;
    }

    // The user in the list is the same object, so it is already changed.
    public Task UpdateAsync(User user) => Task.CompletedTask;

    public Task<User?> GetByIdAsync(Guid id) => Task.FromResult(Users.FirstOrDefault(u => u.Id == id));

    public Task<User?> GetByEmailAsync(string email) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Email == email));

    public Task<List<User>> GetAllAsync() => Task.FromResult(Users.ToList());
}

using SP2026.Infrastructure.Entities;

namespace SP2026.Infrastructure.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id);
    Task<User?> GetUserAsync(string username);
}
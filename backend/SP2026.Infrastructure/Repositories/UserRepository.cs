using Microsoft.EntityFrameworkCore;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Repositories.Interfaces;

namespace SP2026.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly MyDbContext _context;

    public UserRepository(MyDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetUserAsync(string username) => await _context.Set<User>().FirstOrDefaultAsync(u => u.Name == username);
    public async Task<User?> GetByIdAsync(Guid id) => await _context.Set<User>().FirstOrDefaultAsync(u => u.Id == id);
}
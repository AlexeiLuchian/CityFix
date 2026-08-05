using Mapster;
using SP2026.Business.Exceptions;
using SP2026.Business.Interfaces;
using SP2026.Business.Models;
using SP2026.Infrastructure.Repositories.Interfaces;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Repositories.Interfaces;
namespace SP2026.Business.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IRepository<User> _userGenericRepository;

    public UserService(IUserRepository userRepository, IRepository<User> userGenericRepository)
    {
        _userRepository = userRepository;
        _userGenericRepository = userGenericRepository;
    }

    public async Task<UserModel> GetMe(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new BusinessException("User ID is required.");

        var entity = await _userRepository.GetByIdAsync(userId);
        if (entity is null) throw new BusinessException("User not found");

        return entity.Adapt<UserModel>();
    }
    public async Task<IEnumerable<UserModel>> GetAllAsync()
    {
        var users = await _userGenericRepository.FindAsync(u => true);
        return users.Adapt<IEnumerable<UserModel>>();
    }

    public async Task SetAdminAsync(Guid userId, bool isAdmin)
    {
        var user = await _userGenericRepository.GetByIdAsync(userId)
            ?? throw new NotFoundException("User not found");

        user.IsAdmin = isAdmin;
        _userGenericRepository.Update(user);
        await _userGenericRepository.SaveChangesAsync();
    }

    public async Task DeleteUserAsync(Guid userId, Guid currentAdminId)
    {
        if (userId == currentAdminId)
            throw new BusinessException("You cannot delete your own account.");

        var user = await _userGenericRepository.GetByIdAsync(userId)
            ?? throw new NotFoundException("User not found");

        _userGenericRepository.Remove(user);
        await _userGenericRepository.SaveChangesAsync();
    }
}
using SP2026.Business.Models;

namespace SP2026.Business.Interfaces;

public interface IUserService
{
    Task<UserModel> GetMe(Guid userId);
    Task<IEnumerable<UserModel>> GetAllAsync();
    Task SetAdminAsync(Guid userId, bool isAdmin);
    Task DeleteUserAsync(Guid userId, Guid currentAdminId);
}

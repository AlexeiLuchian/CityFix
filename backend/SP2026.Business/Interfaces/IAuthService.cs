using SP2026.Business.Models;

namespace SP2026.Business.Interfaces;

public interface IAuthService
{
    Task RegisterAsync(RegisterModel model);
    Task<AuthResponseModel> LoginAsync(LoginModel model);
    Task<AuthResponseModel> RefreshAsync(string refreshToken);
    Task<bool> EmailExistsAsync(string email);
    Task<bool> NameExistsAsync(string name);
    Task ForgotPasswordAsync(string email);
    Task ResetPasswordAsync(ResetPasswordModel model);
}

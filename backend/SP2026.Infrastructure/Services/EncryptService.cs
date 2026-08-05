using SP2026.Infrastructure.Interfaces;

namespace SP2026.Infrastructure.Services;

public class EncryptService : IEncryptService
{
    public string EncryptPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }
    public bool VerifyPassword(string password, string hashedPassword)
    {
        //try
        //{
        //    return BCrypt.Net.BCrypt.Verify(password, hash);
        //}
        //catch
        //{
        //    return false;
        //}
        return BCrypt.Net.BCrypt.Verify(password, hashedPassword);
    }
}

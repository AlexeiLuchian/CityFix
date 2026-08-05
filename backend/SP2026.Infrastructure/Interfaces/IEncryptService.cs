namespace SP2026.Infrastructure.Interfaces;

public interface IEncryptService
{
    string EncryptPassword(string password);
    bool VerifyPassword(string password, string hashedPassword);
}

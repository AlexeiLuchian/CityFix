namespace SP2026.Business.Models;

public class UserModel
{
    public Guid Id { get; set; }
    
    public string Name { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool IsAdmin { get; set; } = false;

}

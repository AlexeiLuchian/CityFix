namespace SP2026.Infrastructure.Entities;

public class User : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string HashPassword { get; set; } = string.Empty;

    // [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Invalid email format")]
    public string Email { get; set; } = string.Empty;
    public bool IsAdmin { get; set; } = false;

    public ICollection<Report> Reports { get; set; } = new List<Report>();

}

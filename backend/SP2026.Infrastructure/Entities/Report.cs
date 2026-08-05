using SP2026.Infrastructure.Enums;

namespace SP2026.Infrastructure.Entities;

public class Report : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public StatusEnum Status { get; set; }
    public string Description { get; set; } = string.Empty;
    public CategoryEnum Category { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; }
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<StatusHistory> StatusHistories { get; set; } = new List<StatusHistory>();
    public ICollection<Image> Images { get; set; } = new List<Image>();
}

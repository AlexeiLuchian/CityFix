namespace SP2026.Infrastructure.Entities;

public class Comment : BaseEntity
{
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public Guid ReportId { get; set; }
    public Report Report { get; set; }
}

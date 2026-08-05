using SP2026.Infrastructure.Enums;

namespace SP2026.Business.Models;

public class ReportModel
{
    public Guid? Id { get; set; }
    public string Title { get; set; }
    public string Location { get; set; }
    public string Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public StatusEnum Status { get; set; }
    public CategoryEnum Category { get; set; }
    public Guid UserId { get; set; }
    public string? MainImageUrl { get; set; }
    public int CommentsCount { get; set; }
}

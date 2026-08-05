namespace SP2026.Business.Models;

public class CommentModel
{
    public Guid Id { get; set; }
    public string Content { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid ReportId { get; set; }
}

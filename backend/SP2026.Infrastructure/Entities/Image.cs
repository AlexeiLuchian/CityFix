namespace SP2026.Infrastructure.Entities;

public class Image : BaseEntity
{
    public string Path { get; set; } = string.Empty;
    public string BlobName { get; set; } = string.Empty;
    public Guid ReportId { get; set; }
    public Report Report { get; set; }
}

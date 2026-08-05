namespace SP2026.Business.Models;

public class ImageModel
{
    public Guid Id { get; set; }
    public string BlobName { get; set; } = string.Empty;
    public string Path { get; set; }
    public Guid ReportId { get; set; }
}

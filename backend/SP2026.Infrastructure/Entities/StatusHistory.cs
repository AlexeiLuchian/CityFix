using SP2026.Infrastructure.Enums;

namespace SP2026.Infrastructure.Entities;

public class StatusHistory : BaseEntity
{
    public StatusEnum Status { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.Now;
    public Guid ReportId { get; set; }
    public Report Report { get; set; }
}

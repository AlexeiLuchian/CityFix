using SP2026.Infrastructure.Enums;

namespace SP2026.Business.Models;

public class StatusHistoryModel
{
    public Guid Id { get; set; }
    public StatusEnum Status { get; set; }
    public DateTime ChangedAt { get; set; }
    public Guid ReportId { get; set; }
}

using System;
using System.Collections.Generic;
using System.Text;

namespace SP2026.Business.Models;

public class AdminStatsModel
{
    public int TotalReports { get; set; }
    public int TotalUsers { get; set; }
    public int ResolvedReports { get; set; }
    public double ResolutionRate { get; set; }

    public Dictionary<string, int> ByStatus { get; set; } = new();
    public Dictionary<string, int> ByCategory { get; set; } = new();
    public List<MonthlyCount> OverTime { get; set; } = new();
}

public class MonthlyCount
{
    public string Month { get; set; } = string.Empty;
    public int Count { get; set; }
}
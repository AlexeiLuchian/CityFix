using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SP2026.Business.Interfaces;
using SP2026.Infrastructure.Utils;

namespace SP2026.WebApi.Controllers;

[Route("api/admin")]
[ApiController]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(IReportService reportService, ILogger<AdminController> logger)
    {
        _reportService = reportService;
        _logger = logger;
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        _logger.LogInformation("\n\n\nGET Admin Stats - {UserInfo}\n\n\n", UserUtil.GetInfo(User));
        var stats = await _reportService.GetStatsAsync();
        return Ok(stats);
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using SP2026.Business.Interfaces;
using SP2026.Business.Models;
using SP2026.Infrastructure.Enums;
using SP2026.Infrastructure.Utils;
using System.Security.Claims;

namespace SP2026.WebApi.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(IReportService reportService, ILogger<ReportsController> logger)
    {
        _reportService = reportService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] CategoryEnum? category,
        [FromQuery] StatusEnum? status,
        [FromQuery] string? location,
        [FromQuery] string? keyword,
        [FromQuery] string? sortBy,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        _logger.LogInformation("\n\n\nGET Reports - {UserInfo} - Category: {Category}, Status: {Status}, Location: {Location}, Keyword: {Keyword}, SortBy: {SortBy}, Page: {Page}, PageSize: {PageSize}\n\n\n",
            UserUtil.GetInfo(User), category, status, location, keyword, sortBy, page, pageSize);

        var reports = await _reportService.GetAllAsync(category, status, location, keyword, sortBy, page, pageSize);
        return Ok(reports);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(Guid id)
    {
        _logger.LogInformation("\n\n\nGET Report by ID - {UserInfo} - ReportId: {ReportId}\n\n\n", UserUtil.GetInfo(User), id);
        var report = await _reportService.GetByIdAsync(id);
        return Ok(report);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ReportModel model)
    {
        _logger.LogInformation("\n\n\nPOST Create Report - {UserInfo}\n\n\n", UserUtil.GetInfo(User));
        model.UserId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var created = await _reportService.CreateAsync(model);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet("{id}/comments")]
    public async Task<IActionResult> GetComments(Guid id)
    {
        _logger.LogInformation("\n\n\nGET Comments - {UserInfo} - ReportId: {ReportId}\n\n\n", UserUtil.GetInfo(User), id);
        var comments = await _reportService.GetCommentsAsync(id);
        return Ok(comments);
    }

    [HttpGet("{id}/images")]
    public async Task<IActionResult> GetImages(Guid id)
    {
        _logger.LogInformation("\n\n\nGET Images - {UserInfo} - ReportId: {ReportId}\n\n\n", UserUtil.GetInfo(User), id);
        var images = await _reportService.GetImagesAsync(id);
        return Ok(images);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ReportModel model)
    {
        _logger.LogInformation("\n\n\nPUT Update Report - {UserInfo} - ReportId: {ReportId}\n\n\n", UserUtil.GetInfo(User), id);
        var currentUserId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isAdmin = User.IsInRole("Admin");
        await _reportService.UpdateAsync(id, model, currentUserId, isAdmin);
        return NoContent();
    }

    [HttpGet("{id}/history")]
    public async Task<IActionResult> GetHistory(Guid id)
    {
        _logger.LogInformation("\n\n\nGET History - {UserInfo} - ReportId: {ReportId}\n\n\n", UserUtil.GetInfo(User), id);
        var history = await _reportService.GetHistoryAsync(id);
        return Ok(history);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        _logger.LogInformation("\n\n\nDELETE Report - {UserInfo} - ReportId: {ReportId}\n\n\n", UserUtil.GetInfo(User), id);
        var currentUserId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isAdmin = User.IsInRole("Admin");
        await _reportService.DeleteAsync(id, currentUserId, isAdmin);
        return NoContent();
    }

    [HttpPost("{id}/comments")]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] CommentModel model)
    {
        _logger.LogInformation("\n\n\nPOST Add Comment - {UserInfo} - ReportId: {ReportId}\n\n\n", UserUtil.GetInfo(User), id);
        var created = await _reportService.AddCommentAsync(id, model);
        return CreatedAtAction(nameof(GetComments), new { id }, created);
    }

    [HttpPost("{id}/duplicate")]
    public async Task<IActionResult> Duplicate(Guid id)
    {
        _logger.LogInformation("\n\n\nPOST Duplicate Report - {UserInfo} - ReportId: {ReportId}\n\n\n", UserUtil.GetInfo(User), id);
        await _reportService.DuplicateAsync(id);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{id}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] StatusHistoryModel model)
    {
        _logger.LogInformation("\n\n\nPOST Change Status - {UserInfo} - ReportId: {ReportId}, NewStatus: {Status}\n\n\n", UserUtil.GetInfo(User), id, model.Status);
        await _reportService.ChangeStatusAsync(id, model.Status);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id}/comments/{commentId}")]
    public async Task<IActionResult> DeleteComment(Guid id, Guid commentId)
    {
        _logger.LogInformation("\n\n\nDELETE Comment - {UserInfo} - ReportId: {ReportId}, CommentId: {CommentId}\n\n\n", UserUtil.GetInfo(User), id, commentId);
        await _reportService.DeleteCommentAsync(commentId);
        return NoContent();
    }

    [HttpDelete("{imageId}/image")]
    public async Task<IActionResult> DeleteImage(Guid imageId)
    {
        _logger.LogInformation("\n\n\nDELETE Image - {UserInfo} - ImageId: {ImageId}\n\n\n", UserUtil.GetInfo(User), imageId);
        var currentUserId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isAdmin = User.IsInRole("Admin");
        await _reportService.DeleteImageAsync(imageId, currentUserId, isAdmin);
        return NoContent();
    }

    [HttpPost("{id}/image")]
    public async Task<IActionResult> AddImage(Guid id, IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            _logger.LogWarning("\n\n\nPOST Add Image - {UserInfo} - ReportId: {ReportId} - Failed: No file uploaded\n\n\n", UserUtil.GetInfo(User), id);
            return BadRequest("No file uploaded");
        }

        if (!file.ContentType.StartsWith("image/"))
        {
            _logger.LogWarning("\n\n\nPOST Add Image - {UserInfo} - ReportId: {ReportId} - Failed: Invalid file type\n\n\n", UserUtil.GetInfo(User), id);
            return BadRequest("Only image files are allowed");
        }

        _logger.LogInformation("\n\n\nPOST Add Image - {UserInfo} - ReportId: {ReportId}, FileName: {FileName}, FileSize: {FileSize}\n\n\n",
            UserUtil.GetInfo(User), id, file.FileName, file.Length);

        var currentUserId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isAdmin = User.IsInRole("Admin");
        var created = await _reportService.UploadImageAsync(id, file, currentUserId, isAdmin);
        return CreatedAtAction(nameof(GetImages), new { id }, created);
    }

    [HttpGet("odata")]
    [EnableQuery]
    public IActionResult GetOData()
    {
        _logger.LogInformation("\n\n\nGET Reports OData - {UserInfo}\n\n\n", UserUtil.GetInfo(User));
        return Ok(_reportService.Query());
    }
}
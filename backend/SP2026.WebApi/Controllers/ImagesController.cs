using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SP2026.Infrastructure.Repositories.Interfaces;
using SP2026.Infrastructure.Utils;

namespace SP2026.WebApi.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ImagesController : ControllerBase
{
    private readonly ILogger<ImagesController> _logger;
    private readonly IBlobRepository _blobRepository;

    public ImagesController(ILogger<ImagesController> logger, IBlobRepository blobRepository)
    {
        _logger = logger;
        _blobRepository = blobRepository;
    }


    [HttpGet("{blobName}")]
    public async Task<IActionResult> GetImage(string blobName)
    {
        _logger.LogInformation("\n\n\nGET Image by blobName - {UserInfo} - blobName: {blobName}\n\n\n", UserUtil.GetInfo(User), blobName);
        var stream = await _blobRepository.DownloadImageAsync(blobName);
        return File(stream, "image/jpeg");
    }

}

using Microsoft.AspNetCore.Http;

namespace SP2026.Infrastructure.Repositories.Interfaces;

public interface IBlobRepository
{
    Task<string> UploadImageAsync(string blobName, IFormFile file);
    Task<Stream> DownloadImageAsync(string blobName);
    Task<bool> DeleteImageAsync(string blobName);
    Task<List<string>> ListImagesAsync();
}

using Microsoft.AspNetCore.Http;
using SP2026.Infrastructure.Repositories.Interfaces;

namespace SP2026.IntegrationTests.Common;

public class TestBlobRepository : IBlobRepository
{
    private readonly Dictionary<string, byte[]> _storage = new();

    public Task<string> UploadImageAsync(string blobName, IFormFile file)
    {
        using var ms = new MemoryStream();
        file.CopyTo(ms);
        _storage[blobName] = ms.ToArray();
        return Task.FromResult($"/images/{blobName}");
    }

    public Task<Stream> DownloadImageAsync(string blobName)
    {
        if (!_storage.TryGetValue(blobName, out var bytes))
        {
            throw new FileNotFoundException($"Blob '{blobName}' was not found.");
        }

        return Task.FromResult<Stream>(new MemoryStream(bytes, writable: false));
    }

    public Task<bool> DeleteImageAsync(string blobName)
    {
        return Task.FromResult(_storage.Remove(blobName));
    }

    public Task<List<string>> ListImagesAsync()
    {
        return Task.FromResult(_storage.Keys.ToList());
    }
}

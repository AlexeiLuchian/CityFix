using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using SP2026.Infrastructure.Repositories.Interfaces;

namespace SP2026.Infrastructure.Repositories;

public class BlobRepository : IBlobRepository
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly string _containerName = "images";

    public BlobRepository(IConfiguration configuration)
    {
        string storageAccountUri = configuration["AzureStorage:AccountUri"]
                                   ?? throw new ArgumentNullException("AzureStorage:AccountUri configuration is missing.");

        _blobServiceClient = new BlobServiceClient(
            new Uri(storageAccountUri),
            new DefaultAzureCredential());
    }

    public async Task<string> UploadImageAsync(string blobName, IFormFile file)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
        await containerClient.CreateIfNotExistsAsync();

        var blobClient = containerClient.GetBlobClient(blobName);

        var uploadOptions = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders
            {
                ContentType = file.ContentType
            }
        };

        await blobClient.UploadAsync(file.OpenReadStream(), uploadOptions);
        return blobClient.Uri.ToString(); // = https://yourstorageaccount.blob.core.windows.net/images/550e8400-e29b-41d4-a716-446655440000.jpg

        // in Angular 
        // this.imageUrl = response.url;
        // <img [src]="imageUrl" />
    }


    public async Task<Stream> DownloadImageAsync(string blobName)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
        var blobClient = containerClient.GetBlobClient(blobName);
        var download = await blobClient.DownloadAsync();

        return download.Value.Content;
    }

    public async Task<bool> DeleteImageAsync(string blobName)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
        var blobClient = containerClient.GetBlobClient(blobName);
        return await blobClient.DeleteIfExistsAsync();
    }

    public async Task<List<string>> ListImagesAsync()
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
        var blobs = new List<string>();
        await foreach (BlobItem blobItem in containerClient.GetBlobsAsync())
        {
            blobs.Add(blobItem.Name);
        }
        return blobs;
    }

}

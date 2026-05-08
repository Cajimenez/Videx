using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Services;

/// <summary>
/// Azure Blob Storage implementation of IFileStorageService.
/// Enable by setting Storage:Provider = "AzureBlob" in config.
/// </summary>
public class AzureBlobStorageService : IFileStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly string _containerName;
    private readonly string _baseUrl;

    public AzureBlobStorageService(IConfiguration config)
    {
        var connectionString = config["Storage:AzureBlobConnectionString"]
            ?? throw new InvalidOperationException("Azure Blob connection string not configured.");
        _containerName = config["Storage:AzureContainerName"] ?? "videx-media";
        _baseUrl = config["Storage:BaseUrl"] ?? string.Empty;
        _blobServiceClient = new BlobServiceClient(connectionString);
    }

    public async Task<string> UploadVideoAsync(IFormFile file, string folder, CancellationToken ct = default)
        => await UploadFileAsync(file, folder, ct);

    public async Task<string> UploadImageAsync(IFormFile file, string folder, CancellationToken ct = default)
        => await UploadFileAsync(file, folder, ct);

    private async Task<string> UploadFileAsync(IFormFile file, string folder, CancellationToken ct)
    {
        var container = _blobServiceClient.GetBlobContainerClient(_containerName);
        await container.CreateIfNotExistsAsync(cancellationToken: ct);

        var blobName = $"{folder}/{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var blob = container.GetBlobClient(blobName);

        using var stream = file.OpenReadStream();
        await blob.UploadAsync(stream, overwrite: true, cancellationToken: ct);

        return blobName;
    }

    public async Task DeleteFileAsync(string filePath, CancellationToken ct = default)
    {
        var container = _blobServiceClient.GetBlobContainerClient(_containerName);
        await container.GetBlobClient(filePath).DeleteIfExistsAsync(cancellationToken: ct);
    }

    public async Task<bool> FileExistsAsync(string filePath, CancellationToken ct = default)
    {
        var container = _blobServiceClient.GetBlobContainerClient(_containerName);
        return await container.GetBlobClient(filePath).ExistsAsync(ct);
    }

    public string GetPublicUrl(string filePath)
        => $"{_baseUrl}/{_containerName}/{filePath}";

    public Task<Application.Interfaces.Services.StorageStreamResult?> GetFileStreamAsync(
        string filePath, string? rangeHeader, CancellationToken ct = default)
    {
        // Azure Blob supports direct public URLs; proxy not implemented here.
        return Task.FromResult<Application.Interfaces.Services.StorageStreamResult?>(null);
    }

    public Task<string> GetPresignedUrlAsync(string filePath, TimeSpan? expiry = null, CancellationToken ct = default)
        => Task.FromResult(GetPublicUrl(filePath)); // Azure Blob public URLs are already accessible
}

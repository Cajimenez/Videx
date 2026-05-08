using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Services;

public class LocalFileStorageService : IFileStorageService
{
    private readonly string _basePath;
    private readonly string _baseUrl;

    public LocalFileStorageService(IConfiguration config)
    {
        _basePath = config["Storage:LocalPath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        _baseUrl = config["Storage:BaseUrl"] ?? "/uploads";
        Directory.CreateDirectory(_basePath);
    }

    public async Task<string> UploadVideoAsync(IFormFile file, string folder, CancellationToken ct = default)
    {
        var directory = Path.Combine(_basePath, folder);
        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var filePath = Path.Combine(directory, fileName);

        using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream, ct);

        return Path.Combine(folder, fileName).Replace("\\", "/");
    }

    public async Task<string> UploadImageAsync(IFormFile file, string folder, CancellationToken ct = default)
        => await UploadVideoAsync(file, folder, ct);

    public Task DeleteFileAsync(string filePath, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_basePath, filePath);
        if (File.Exists(fullPath))
            File.Delete(fullPath);
        return Task.CompletedTask;
    }

    public Task<bool> FileExistsAsync(string filePath, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_basePath, filePath);
        return Task.FromResult(File.Exists(fullPath));
    }

    public string GetPublicUrl(string filePath)
        => $"{_baseUrl}/{filePath}".Replace("\\", "/");

    // For local dev, the "presigned" URL is just the public URL — no signing needed.
    public Task<string> GetPresignedUrlAsync(string filePath, TimeSpan? expiry = null, CancellationToken ct = default)
        => Task.FromResult(GetPublicUrl(filePath));

    public async Task<Application.Interfaces.Services.StorageStreamResult?> GetFileStreamAsync(
        string filePath, string? rangeHeader, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_basePath, filePath.TrimStart('/'));
        if (!File.Exists(fullPath)) return null;

        var info        = new FileInfo(fullPath);
        var totalLength = info.Length;
        var contentType = "video/mp4";

        long start = 0, end = totalLength - 1;
        var isPartial = false;

        if (!string.IsNullOrWhiteSpace(rangeHeader) &&
            rangeHeader.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase))
        {
            var parts = rangeHeader[6..].Split('-');
            if (parts.Length == 2)
            {
                if (long.TryParse(parts[0], out var s)) start = s;
                end = long.TryParse(parts[1], out var e) ? e : totalLength - 1;
                isPartial = true;
            }
        }

        var length = end - start + 1;
        var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        stream.Seek(start, SeekOrigin.Begin);

        await Task.CompletedTask;
        return new Application.Interfaces.Services.StorageStreamResult(
            stream, contentType, length, isPartial, start, end, totalLength);
    }
}

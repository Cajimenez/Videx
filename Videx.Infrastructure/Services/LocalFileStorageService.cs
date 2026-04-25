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
}

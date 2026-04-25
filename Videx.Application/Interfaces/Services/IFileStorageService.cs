using Microsoft.AspNetCore.Http;

namespace Videx.Application.Interfaces.Services;

public interface IFileStorageService
{
    Task<string> UploadVideoAsync(IFormFile file, string folder, CancellationToken ct = default);
    Task<string> UploadImageAsync(IFormFile file, string folder, CancellationToken ct = default);
    Task DeleteFileAsync(string filePath, CancellationToken ct = default);
    Task<bool> FileExistsAsync(string filePath, CancellationToken ct = default);
    string GetPublicUrl(string filePath);
}

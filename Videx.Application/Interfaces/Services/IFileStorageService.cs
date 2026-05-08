using Microsoft.AspNetCore.Http;

namespace Videx.Application.Interfaces.Services;

public interface IFileStorageService
{
    Task<string> UploadVideoAsync(IFormFile file, string folder, CancellationToken ct = default);
    Task<string> UploadImageAsync(IFormFile file, string folder, CancellationToken ct = default);
    Task DeleteFileAsync(string filePath, CancellationToken ct = default);
    Task<bool> FileExistsAsync(string filePath, CancellationToken ct = default);
    string GetPublicUrl(string filePath);

    /// <summary>
    /// Opens a read stream directly from storage using authenticated access.
    /// Supports byte-range requests for video seeking.
    /// Returns null if the file does not exist.
    /// </summary>
    Task<StorageStreamResult?> GetFileStreamAsync(string filePath, string? rangeHeader, CancellationToken ct = default);

    /// <summary>
    /// Generates a pre-signed URL that grants temporary direct access to the stored file.
    /// Used so FFmpeg/ffprobe can fetch files directly from storage for transcoding.
    /// </summary>
    Task<string> GetPresignedUrlAsync(string filePath, TimeSpan? expiry = null, CancellationToken ct = default);
}

public record StorageStreamResult(
    Stream Stream,
    string ContentType,
    long ContentLength,
    bool IsPartial,
    long RangeStart,
    long RangeEnd,
    long TotalLength);

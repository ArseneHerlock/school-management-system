using Microsoft.Extensions.Configuration;
using NewsService.Application.Interfaces;

namespace NewsService.Infrastructure.Storage;

/// <summary>
/// Luu file tren local filesystem.
/// Co the thay the bang MinIO / Azure Blob / S3 trong production.
/// </summary>
public class LocalFileStorageService : IFileStorageService
{
    private readonly string _basePath;

    public LocalFileStorageService(IConfiguration configuration)
    {
        _basePath = configuration["FileStorage:BasePath"]
            ?? Path.Combine(Directory.GetCurrentDirectory(), "uploads");
        Directory.CreateDirectory(_basePath);
    }

    public async Task<string> LuuFileAsync(
        Stream fileStream, string tenFile, string kieuFile, CancellationToken ct = default)
    {
        var extension = Path.GetExtension(tenFile);
        var uniqueName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(_basePath, uniqueName);

        await using var fs = File.Create(fullPath);
        await fileStream.CopyToAsync(fs, ct);

        // Tra ve URL tuong doi de client truy cap qua static files
        return $"/uploads/{uniqueName}";
    }

    public Task XoaFileAsync(string duongDan, CancellationToken ct = default)
    {
        var fileName = Path.GetFileName(duongDan);
        var fullPath = Path.Combine(_basePath, fileName);
        if (File.Exists(fullPath))
            File.Delete(fullPath);
        return Task.CompletedTask;
    }
}

using MediaService.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace MediaService.Infrastructure.Services;

public class FileStorageService : IFileStorageService
{
    private string _basePath;

    public FileStorageService(IConfiguration configuration)
    {
        var rawPath = configuration["FileStorage:BasePath"] ?? "uploads";
        try
        {
            _basePath = Path.IsPathRooted(rawPath) ? rawPath : Path.Combine(Directory.GetCurrentDirectory(), rawPath);
            EnsureDirectory();
        }
        catch
        {
            _basePath = Path.Combine(Path.GetTempPath(), "school_uploads");
            EnsureDirectory();
        }
    }

    private void EnsureDirectory()
    {
        try
        {
            if (!Directory.Exists(_basePath))
            {
                Directory.CreateDirectory(_basePath);
            }
        }
        catch
        {
            _basePath = Path.Combine(Path.GetTempPath(), "school_uploads");
            if (!Directory.Exists(_basePath))
            {
                Directory.CreateDirectory(_basePath);
            }
        }
    }

    public async Task<string> SaveFileAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("File is empty");

        EnsureDirectory();

        var originalFileName = Path.GetFileName(file.FileName);
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            originalFileName = originalFileName.Replace(c, '_');
        }

        if (originalFileName.Length > 200) originalFileName = originalFileName.Substring(0, 200);
        var uniqueFileName = $"{Guid.NewGuid()}_{originalFileName}".Trim();
        var filePath = Path.Combine(_basePath, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        return uniqueFileName;
    }

    public void DeleteFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return;

        var safeFileName = Path.GetFileName(filePath);
        var fullPath = Path.Combine(_basePath, safeFileName);
        var resolvedBase = Path.GetFullPath(_basePath);
        var resolvedFull = Path.GetFullPath(fullPath);

        if (!resolvedFull.StartsWith(resolvedBase, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (File.Exists(resolvedFull))
        {
            File.Delete(resolvedFull);
        }
    }

    public string? GetFileFullPath(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return null;

        var safeFileName = Path.GetFileName(filePath);
        var fullPath = Path.Combine(_basePath, safeFileName);
        var resolvedBase = Path.GetFullPath(_basePath);
        var resolvedFull = Path.GetFullPath(fullPath);

        if (!resolvedFull.StartsWith(resolvedBase, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return File.Exists(resolvedFull) ? resolvedFull : null;
    }
}

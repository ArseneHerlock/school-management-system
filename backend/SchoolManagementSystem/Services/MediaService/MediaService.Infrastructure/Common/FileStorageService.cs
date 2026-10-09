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
    private readonly string _basePath;

    public FileStorageService(IConfiguration configuration)
    {
        var rawPath = configuration["FileStorage:BasePath"] ?? "uploads";
        try
        {
            _basePath = Path.IsPathRooted(rawPath) ? rawPath : Path.Combine(Directory.GetCurrentDirectory(), rawPath);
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

        var originalFileName = Path.GetFileName(file.FileName);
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
        var fullPath = Path.Combine(_basePath, filePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}

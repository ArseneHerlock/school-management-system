using Microsoft.AspNetCore.Http;
using System.Threading;
using System.Threading.Tasks;

namespace MediaService.Application.Interfaces;

public interface IFileStorageService
{
    Task<string> SaveFileAsync(IFormFile file, CancellationToken cancellationToken = default);
    void DeleteFile(string filePath);
    string? GetFileFullPath(string filePath);
}

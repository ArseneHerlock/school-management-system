namespace NewsService.Application.Interfaces;

public interface IFileStorageService
{
    /// <summary>Lưu file và trả về đường dẫn tương đối</summary>
    Task<string> LuuFileAsync(Stream fileStream, string tenFile, string kieuFile, CancellationToken ct = default);

    /// <summary>Xóa file theo đường dẫn</summary>
    Task XoaFileAsync(string duongDan, CancellationToken ct = default);
}

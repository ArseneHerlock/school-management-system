using NewsService.Domain.Common;

namespace NewsService.Domain.Entities;

/// <summary>File đính kèm (hình ảnh, tài liệu) của tin tức</summary>
public class Media : Entity
{
    public Guid TinTucId { get; private set; }
    public string TenFile { get; private set; } = string.Empty;

    /// <summary>Đường dẫn tương đối hoặc URL tới file</summary>
    public string DuongDan { get; private set; } = string.Empty;

    /// <summary>MIME type (vd: image/png, application/pdf)</summary>
    public string KieuFile { get; private set; } = string.Empty;

    /// <summary>Kích thước file tính bằng byte</summary>
    public long KichThuoc { get; private set; }
    public DateTime NgayTai { get; private set; }

    private Media() { }

    public static Media Tao(Guid tinTucId, string tenFile, string duongDan, string kieuFile, long kichThuoc)
    {
        return new Media
        {
            TinTucId = tinTucId,
            TenFile = tenFile,
            DuongDan = duongDan,
            KieuFile = kieuFile,
            KichThuoc = kichThuoc,
            NgayTai = DateTime.UtcNow
        };
    }
}

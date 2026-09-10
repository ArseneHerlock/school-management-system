using NewsService.Domain.Common;
using NewsService.Domain.Enums;

namespace NewsService.Domain.Entities;

/// <summary>Thực thể tin tức / thông báo của trường</summary>
public class TinTuc : Entity
{
    public string TieuDe { get; private set; } = string.Empty;
    public string? TomTat { get; private set; }
    public PhamViApDung PhamVi { get; private set; }
    public TrangThaiTinTuc TrangThai { get; private set; }
    public DateTime NgayTao { get; private set; }
    public DateTime? NgayCapNhat { get; private set; }
    public DateTime? NgayXuatBan { get; private set; }

    /// <summary>ID nhân sự (tác giả) — tham chiếu sang AuthService</summary>
    public Guid NhanSuId { get; private set; }

    // Navigation properties
    public ChiTietTinTuc? ChiTiet { get; private set; }

    private readonly List<Media> _danhSachMedia = new();
    public IReadOnlyCollection<Media> DanhSachMedia => _danhSachMedia.AsReadOnly();

    // EF Core constructor
    private TinTuc() { }

    /// <summary>Tạo tin tức mới ở trạng thái Nháp</summary>
    public static TinTuc Tao(string tieuDe, string? tomTat, PhamViApDung phamVi, Guid nhanSuId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tieuDe);
        return new TinTuc
        {
            TieuDe = tieuDe.Trim(),
            TomTat = tomTat?.Trim(),
            PhamVi = phamVi,
            TrangThai = TrangThaiTinTuc.Nhap,
            NgayTao = DateTime.UtcNow,
            NhanSuId = nhanSuId
        };
    }

    /// <summary>Cập nhật thông tin cơ bản tin tức</summary>
    public void CapNhat(string tieuDe, string? tomTat, PhamViApDung phamVi)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tieuDe);
        TieuDe = tieuDe.Trim();
        TomTat = tomTat?.Trim();
        PhamVi = phamVi;
        NgayCapNhat = DateTime.UtcNow;
    }

    /// <summary>Xuất bản tin tức</summary>
    public void XuatBan()
    {
        if (TrangThai == TrangThaiTinTuc.DaXoa)
            throw new InvalidOperationException("Không thể xuất bản tin tức đã xóa.");
        TrangThai = TrangThaiTinTuc.DaXuatBan;
        NgayXuatBan = DateTime.UtcNow;
    }

    /// <summary>Soft delete</summary>
    public void Xoa()
    {
        TrangThai = TrangThaiTinTuc.DaXoa;
        NgayCapNhat = DateTime.UtcNow;
    }

    public void DatChiTiet(ChiTietTinTuc chiTiet)
    {
        ArgumentNullException.ThrowIfNull(chiTiet);
        ChiTiet = chiTiet;
    }

    public void ThemMedia(Media media)
    {
        ArgumentNullException.ThrowIfNull(media);
        _danhSachMedia.Add(media);
    }
}

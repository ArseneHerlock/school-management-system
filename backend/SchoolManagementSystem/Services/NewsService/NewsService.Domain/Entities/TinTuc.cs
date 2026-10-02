using NewsService.Domain.Common;
using NewsService.Domain.Enums;

namespace NewsService.Domain.Entities;

/// <summary>Thá»±c thá»ƒ tin tá»©c / thĂ´ng bĂ¡o cá»§a trÆ°á»ng</summary>
public class TinTuc : Entity
{
    public string TieuDe { get; private set; } = string.Empty;
    public string? TomTat { get; private set; }
    public PhamViApDung PhamVi { get; private set; }
    public TrangThaiTinTuc TrangThai { get; private set; }
    public DateTime NgayTao { get; private set; }
    public DateTime? NgayCapNhat { get; private set; }
    public DateTime? NgayXuatBan { get; private set; }

    /// <summary>ID nhĂ¢n sá»± (tĂ¡c giáº£) â€” tham chiáº¿u sang AuthService</summary>
    public Guid NhanSuId { get; private set; }

    // Navigation properties
    public ChiTietTinTuc? ChiTiet { get; private set; }


    // EF Core constructor
    private TinTuc() { }

    /// <summary>Táº¡o tin tá»©c má»›i á»Ÿ tráº¡ng thĂ¡i NhĂ¡p</summary>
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

    /// <summary>Cáº­p nháº­t thĂ´ng tin cÆ¡ báº£n tin tá»©c</summary>
    public void CapNhat(string tieuDe, string? tomTat, PhamViApDung phamVi)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tieuDe);
        TieuDe = tieuDe.Trim();
        TomTat = tomTat?.Trim();
        PhamVi = phamVi;
        NgayCapNhat = DateTime.UtcNow;
    }

    /// <summary>Xuáº¥t báº£n tin tá»©c</summary>
    public void XuatBan()
    {
        if (TrangThai == TrangThaiTinTuc.DaXoa)
            throw new InvalidOperationException("KhĂ´ng thá»ƒ xuáº¥t báº£n tin tá»©c Ä‘Ă£ xĂ³a.");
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
}


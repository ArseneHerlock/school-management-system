using NewsService.Domain.Entities;
using NewsService.Domain.Enums;

namespace NewsService.Domain.Interfaces.Repositories;

public interface ITinTucRepository
{
    /// <summary>Lấy tin tức theo ID (bao gồm cả bị xóa)</summary>
    Task<TinTuc?> LayTheoIdAsync(Guid id, CancellationToken ct = default);

    Task<(IReadOnlyList<TinTuc> Items, int Total)> LayDanhSachAsync(
        int trang,
        int soLuongMoiTrang,
        TrangThaiTinTuc? trangThai = null,
        PhamViApDung? phamVi = null,
        CancellationToken ct = default);

    Task<(IReadOnlyList<TinTuc> Items, int Total)> LayDanhSachAsync(
        int trang,
        int soLuongMoiTrang,
        TrangThaiTinTuc? trangThai,
        PhamViApDung? phamVi,
        string? tuKhoa,
        CancellationToken ct = default);

    Task ThemAsync(TinTuc tinTuc, CancellationToken ct = default);
    Task<bool> TonTaiAsync(Guid id, CancellationToken ct = default);
}

using NewsService.Domain.Enums;

namespace NewsService.Application.DTOs;

public record TinTucDto
{
    public Guid Id { get; init; }
    public string TieuDe { get; init; } = string.Empty;
    public string? TomTat { get; init; }
    public PhamViApDung PhamVi { get; init; }
    public TrangThaiTinTuc TrangThai { get; init; }
    public DateTime NgayTao { get; init; }
    public DateTime? NgayCapNhat { get; init; }
    public DateTime? NgayXuatBan { get; init; }
    public Guid NhanSuId { get; init; }
    public string? NoiDung { get; init; }
    public IReadOnlyList<MediaDto> DanhSachMedia { get; init; } = Array.Empty<MediaDto>();
}

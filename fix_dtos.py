import os

BASE = r"C:\school-management-system\backend\SchoolManagementSystem\Services\NewsService\NewsService.Application\DTOs"

# TinTucDto
with open(os.path.join(BASE, "TinTucDto.cs"), "w", encoding="utf-8") as f:
    f.write("""using NewsService.Domain.Enums;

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
""")

# TinTucSummaryDto
with open(os.path.join(BASE, "TinTucSummaryDto.cs"), "w", encoding="utf-8") as f:
    f.write("""using NewsService.Domain.Enums;

namespace NewsService.Application.DTOs;

public record TinTucSummaryDto
{
    public Guid Id { get; init; }
    public string TieuDe { get; init; } = string.Empty;
    public string? TomTat { get; init; }
    public PhamViApDung PhamVi { get; init; }
    public TrangThaiTinTuc TrangThai { get; init; }
    public DateTime NgayTao { get; init; }
    public DateTime? NgayXuatBan { get; init; }
    public Guid NhanSuId { get; init; }
    public int SoLuongMedia { get; init; }
}
""")

# MediaDto
with open(os.path.join(BASE, "MediaDto.cs"), "w", encoding="utf-8") as f:
    f.write("""namespace NewsService.Application.DTOs;

public record MediaDto
{
    public Guid Id { get; init; }
    public Guid TinTucId { get; init; }
    public string TenFile { get; init; } = string.Empty;
    public string DuongDan { get; init; } = string.Empty;
    public string KieuFile { get; init; } = string.Empty;
    public long KichThuoc { get; init; }
    public DateTime NgayTai { get; init; }
}
""")

print("Updated all DTOs for AutoMapper compatibility.")

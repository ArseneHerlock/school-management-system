using ScheduleService.Domain.Enums;

namespace ScheduleService.Application.DTOs;

public class ScheduleDto
{
    public string Id { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public LoaiSuKien LoaiSuKien { get; set; }
    public string TenLoaiSuKien { get; set; } = string.Empty;
    public DateOnly Ngay { get; set; }
    public string? GioBatDau { get; set; }
    public string? GioKetThuc { get; set; }
    public string? DiaDiem { get; set; }
    public string? LopId { get; set; }
    public string? TenLop { get; set; }
    public bool IsToanTruong { get; set; }
    public string NguoiTaoId { get; set; } = string.Empty;
    public string TenNguoiTao { get; set; } = string.Empty;
    public string VaiTroNguoiTao { get; set; } = string.Empty;
    public TrangThaiDuyet TrangThai { get; set; }
    public string TenTrangThai { get; set; } = string.Empty;
    public string? NguoiDuyetId { get; set; }
    public string? TenNguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public string? LyDoTuChoi { get; set; }
    public string? GhiChu { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateScheduleDto
{
    public string TieuDe { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public LoaiSuKien LoaiSuKien { get; set; } = LoaiSuKien.HoatDong;
    public DateOnly Ngay { get; set; }
    public string? GioBatDau { get; set; }
    public string? GioKetThuc { get; set; }
    public string? DiaDiem { get; set; }
    public string? LopId { get; set; }
    public string? TenLop { get; set; }
    public bool IsToanTruong { get; set; } = false;
    public string NguoiTaoId { get; set; } = string.Empty;
    public string TenNguoiTao { get; set; } = string.Empty;
    public string VaiTroNguoiTao { get; set; } = "GiaoVien"; // "Admin" hoặc "GiaoVien"
    public string? GhiChu { get; set; }
}

public class UpdateScheduleDto
{
    public string TieuDe { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public LoaiSuKien LoaiSuKien { get; set; }
    public DateOnly Ngay { get; set; }
    public string? GioBatDau { get; set; }
    public string? GioKetThuc { get; set; }
    public string? DiaDiem { get; set; }
    public string? LopId { get; set; }
    public string? TenLop { get; set; }
    public bool IsToanTruong { get; set; }
    public string? GhiChu { get; set; }
    public string NguoiCapNhatId { get; set; } = string.Empty;
    public string VaiTroNguoiCapNhat { get; set; } = "GiaoVien";
}

public class ApproveScheduleDto
{
    public string NguoiDuyetId { get; set; } = string.Empty;
    public string TenNguoiDuyet { get; set; } = string.Empty;
    public string? GhiChu { get; set; }
}

public class RejectScheduleDto
{
    public string NguoiDuyetId { get; set; } = string.Empty;
    public string TenNguoiDuyet { get; set; } = string.Empty;
    public string LyDoTuChoi { get; set; } = string.Empty;
}

public class ScheduleFilterDto
{
    public string? Search { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int? Thang { get; set; }
    public int? Nam { get; set; }
    public string? LopId { get; set; }
    public LoaiSuKien? LoaiSuKien { get; set; }
    public TrangThaiDuyet? TrangThai { get; set; }
    public string? Role { get; set; } // "Admin", "Teacher" / "GiaoVien", "Parent" / "PhuHuynh"
    public string? UserId { get; set; }
}

public class MonthlyStatisticsDto
{
    public int Thang { get; set; }
    public int Nam { get; set; }
    public int TongSo { get; set; }
    public int SoHoatDong { get; set; }
    public int SoHop { get; set; }
    public int SoKiemTra { get; set; }
    public int SoLeNghi { get; set; }
    public int SoNhacNho { get; set; }
    public int SoTietHoc { get; set; }
    public int SoChoDuyet { get; set; }
    public int SoDaDuyet { get; set; }
}

public class UpcomingScheduleItemDto
{
    public string Id { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public LoaiSuKien LoaiSuKien { get; set; }
    public string TenLoaiSuKien { get; set; } = string.Empty;
    public DateOnly Ngay { get; set; }
    public string? GioBatDau { get; set; }
    public string RelativeTime { get; set; } = string.Empty; // "Ngày mai · 07:00", "2 ngày nữa · 08:30"
    public string? DiaDiem { get; set; }
    public string? TenLop { get; set; }
}

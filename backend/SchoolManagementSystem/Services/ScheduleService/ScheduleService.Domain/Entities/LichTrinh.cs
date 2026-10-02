using ScheduleService.Domain.Enums;

namespace ScheduleService.Domain.Entities;

public class LichTrinh
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Tiêu đề sự kiện hoặc tiết học (ví dụ: "Dạy toán – Đếm số", "Họp phụ huynh", "Thể dục sáng")
    /// </summary>
    public string TieuDe { get; set; } = string.Empty;

    /// <summary>
    /// Mô tả chi tiết hoặc dặn dò
    /// </summary>
    public string? MoTa { get; set; }

    /// <summary>
    /// Loại sự kiện (Hoạt động, Họp, Kiểm tra, Lễ/nghỉ, Nhắc nhở, Tiết học)
    /// </summary>
    public LoaiSuKien LoaiSuKien { get; set; } = LoaiSuKien.HoatDong;

    /// <summary>
    /// Ngày diễn ra sự kiện
    /// </summary>
    public DateOnly Ngay { get; set; }

    /// <summary>
    /// Giờ bắt đầu (định dạng HH:mm, ví dụ "08:30")
    /// </summary>
    public string? GioBatDau { get; set; }

    /// <summary>
    /// Giờ kết thúc (định dạng HH:mm, ví dụ "10:00")
    /// </summary>
    public string? GioKetThuc { get; set; }

    /// <summary>
    /// Địa điểm (ví dụ: "Phòng B3", "Sân trường", "Hội trường")
    /// </summary>
    public string? DiaDiem { get; set; }

    /// <summary>
    /// ID lớp học (nếu sự kiện dành riêng cho một lớp)
    /// </summary>
    public string? LopId { get; set; }

    /// <summary>
    /// Tên lớp học (ví dụ: "Hoa Hướng Dương", "Chồi 2")
    /// </summary>
    public string? TenLop { get; set; }

    /// <summary>
    /// Sự kiện áp dụng cho toàn trường
    /// </summary>
    public bool IsToanTruong { get; set; } = false;

    /// <summary>
    /// ID người tạo (Admin hoặc Giáo viên)
    /// </summary>
    public string NguoiTaoId { get; set; } = string.Empty;

    /// <summary>
    /// Tên người tạo (ví dụ: "Cô Nguyễn Thị Lan" hoặc "Quản trị viên")
    /// </summary>
    public string TenNguoiTao { get; set; } = string.Empty;

    /// <summary>
    /// Vai trò người tạo ("Admin", "GiaoVien", "Teacher")
    /// </summary>
    public string VaiTroNguoiTao { get; set; } = "GiaoVien";

    /// <summary>
    /// Trạng thái duyệt: Pending (chờ duyệt), Approved (đã duyệt), Rejected (từ chối)
    /// </summary>
    public TrangThaiDuyet TrangThai { get; set; } = TrangThaiDuyet.Pending;

    /// <summary>
    /// ID Admin đã phê duyệt / từ chối
    /// </summary>
    public string? NguoiDuyetId { get; set; }

    /// <summary>
    /// Tên Admin phê duyệt
    /// </summary>
    public string? TenNguoiDuyet { get; set; }

    /// <summary>
    /// Thời gian duyệt
    /// </summary>
    public DateTime? NgayDuyet { get; set; }

    /// <summary>
    /// Lý do từ chối nếu không được duyệt
    /// </summary>
    public string? LyDoTuChoi { get; set; }

    /// <summary>
    /// Ghi chú nội bộ
    /// </summary>
    public string? GhiChu { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}

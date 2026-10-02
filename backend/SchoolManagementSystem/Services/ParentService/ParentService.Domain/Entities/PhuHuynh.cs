namespace ParentService.Domain.Entities;

public class PhuHuynh
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string HoTen { get; set; } = string.Empty;

    public string SoDienThoai { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? DiaChi { get; set; }

    public string? MoiQuanHe { get; set; } // Ví dụ: Cha, Mẹ, Người giám hộ...

    public string? NgheNghiep { get; set; }

    public string? NoiLamViec { get; set; }

    public string? CCCD { get; set; }

    public DateTime? NgaySinh { get; set; }

    public string? GioiTinh { get; set; }

    public string? TaiKhoanId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}

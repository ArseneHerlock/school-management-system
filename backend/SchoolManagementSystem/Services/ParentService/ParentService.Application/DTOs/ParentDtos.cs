namespace ParentService.Application.DTOs;

public class ParentDto
{
    public string Id { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? DiaChi { get; set; }
    public string? MoiQuanHe { get; set; }
    public string? NgheNghiep { get; set; }
    public string? NoiLamViec { get; set; }
    public string? CCCD { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string? TaiKhoanId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateParentDto
{
    public string? Id { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? DiaChi { get; set; }
    public string? MoiQuanHe { get; set; }
    public string? NgheNghiep { get; set; }
    public string? NoiLamViec { get; set; }
    public string? CCCD { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string? TaiKhoanId { get; set; }
}

public class UpdateParentDto
{
    public string HoTen { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? DiaChi { get; set; }
    public string? MoiQuanHe { get; set; }
    public string? NgheNghiep { get; set; }
    public string? NoiLamViec { get; set; }
    public string? CCCD { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string? TaiKhoanId { get; set; }
}

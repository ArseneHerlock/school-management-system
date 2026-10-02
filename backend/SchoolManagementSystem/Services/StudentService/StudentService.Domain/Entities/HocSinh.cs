namespace StudentService.Domain.Entities;

public class HocSinh
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string TenHocSinh { get; set; } = string.Empty;

    public DateTime NgaySinh { get; set; }

    public string GioiTinh { get; set; } = string.Empty;

    public string DiaChi { get; set; } = string.Empty;

    public string? LopId { get; set; }

    public string TrangThaiHoc { get; set; } = "Đang học";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Navigation property - Bảng liên kết phụ huynh thuộc StudentService
    public virtual ICollection<HocSinh_PhuHuynh> PhuHuynhLienKets { get; set; } = new List<HocSinh_PhuHuynh>();
}

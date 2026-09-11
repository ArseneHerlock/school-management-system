namespace StudentService.Domain.Entities;

public class PhuHuynh
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string HoTen { get; set; } = string.Empty;

    public string SoDienThoai { get; set; } = string.Empty;

    public string? TaiKhoanId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Navigation property
    public virtual ICollection<PhuHuynh_HocSinh> PhuHuynh_HocSinhs { get; set; } = new List<PhuHuynh_HocSinh>();
}

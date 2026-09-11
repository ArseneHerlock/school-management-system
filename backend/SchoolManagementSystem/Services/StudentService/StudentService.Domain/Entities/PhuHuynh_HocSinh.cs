namespace StudentService.Domain.Entities;

public class PhuHuynh_HocSinh
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string PhuHuynhId { get; set; } = string.Empty;

    public string HocSinhId { get; set; } = string.Empty;

    public string QuanHe { get; set; } = string.Empty;

    public bool LaLienHeChinh { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual PhuHuynh PhuHuynh { get; set; } = null!;

    public virtual HocSinh HocSinh { get; set; } = null!;
}

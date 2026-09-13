namespace StudentService.Domain.Entities;

public class HocSinh_PhuHuynh
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string HocSinhId { get; set; } = string.Empty;

    /// <summary>
    /// Mã tham chiếu phụ huynh sang ParentService thông qua gRPC
    /// </summary>
    public string PhuHuynhId { get; set; } = string.Empty;

    public string QuanHe { get; set; } = "Người giám hộ";

    public bool LaLienHeChinh { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property nội bộ service
    public virtual HocSinh HocSinh { get; set; } = null!;
}

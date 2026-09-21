namespace GradeService.Domain.Entities;

public class Khoi
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string MaKhoi { get; set; } = string.Empty;
    public string TenKhoi { get; set; } = string.Empty;
    public int DoTuoiBatDau { get; set; }
    public int DoTuoiKetThuc { get; set; }
    public string? MoTa { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
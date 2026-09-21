namespace GradeService.Application.DTOs;

public class GradeDto
{
    public Guid Id { get; set; }
    public string MaKhoi { get; set; } = string.Empty;
    public string TenKhoi { get; set; } = string.Empty;
    public int DoTuoiBatDau { get; set; }
    public int DoTuoiKetThuc { get; set; }
    public string? MoTa { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateGradeDto
{
    public string? Id { get; set; }
    public string MaKhoi { get; set; } = string.Empty;
    public string TenKhoi { get; set; } = string.Empty;
    public int DoTuoiBatDau { get; set; }
    public int DoTuoiKetThuc { get; set; }
    public string? MoTa { get; set; }
}

public class UpdateGradeDto
{
    public string TenKhoi { get; set; } = string.Empty;
    public int DoTuoiBatDau { get; set; }
    public int DoTuoiKetThuc { get; set; }
    public string? MoTa { get; set; }
}